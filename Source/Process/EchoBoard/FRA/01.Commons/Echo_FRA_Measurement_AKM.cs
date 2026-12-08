using FZ4P.DriverIc.I2CBase;
using FZ4P.DriverIc.I2CBase.Interfaces;
using FZ4P.DriverIc.Interfaces;
using FZ4P.DriverIc.OISIC;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace FZ4P
{
    public class Echo_FRA_Measurement_AKM : Ehco_BoardBase
    {
        private IFRAFunction _fraFunction;
        private IOneTwoBytesDrivingIC _i2cControl;

        private Action<int, string> LogAction;

        public Echo_FRA_Measurement_AKM(IFRAFunction fraFunction, IOneTwoBytesDrivingIC i2cControl, Action<int, string> collback) : 
            base(i2cControl, fraFunction)
        {
            _fraFunction = fraFunction;
            _i2cControl = i2cControl as IOneTwoBytesDrivingIC ??
                throw new ArgumentException($"{fraFunction.GetType().Name} must implement {nameof(IOneTwoBytesDrivingIC)}");

            LogAction = collback;
        }

        public int Echo_FRA_Single_Measurement(int ch, ref sFRA_Margin fra_result, ref sFRA_TestSetting fra_setting, ref double[] freq_buf, ref double[] gain_buf, ref double[] phase_buf, ref int SearchCnt, bool fullScanUse = true, bool gmtest = false)
        {
            byte[] u08_dat1 = new byte[1] { 0x00 };
            byte[] u08_dat2 = new byte[1] { 0x00 };
            byte[] board_info = new byte[1] { 0x00 };
            int cnt = 0;
            byte[] sts_check = new byte[1] { 0x00 };
            byte[] err_list = new byte[1] { 0x00 };
            //int freq;
            double gain, phase, freq = 0, gain10Hz = 0;
            double echo_resolution = 0.0;

            double[] echo_temp = new double[fra_setting.test_point];
            double prephase = 0;

            /* ==================================
             * Calculate Frequency step (+ dedup)
             * - Protect test_point == 1
             * ================================== */
            if (fra_setting.test_point == 1)
            {
                freq_buf[0] = (double)fra_setting.start_freq;
            }
            else
            {
                for (int i = 0; i < fra_setting.test_point; i++)
                {
                    freq_buf[i] = Math.Floor(fra_setting.start_freq *
                                        Math.Exp(Math.Log(fra_setting.end_freq / (double)fra_setting.start_freq) /
                                            (double)(fra_setting.test_point - 1) * i));

                    echo_resolution = (freq_buf[i] < 1000.0) ? (6000.0 / 4096.0) : (12000.0 / 4096.0);

                    while (true)
                    {
                        /* Snap to echo resolution grid */
                        echo_temp[i] = Math.Floor(((freq_buf[i] / echo_resolution) + 0.5)) * echo_resolution;

                        if (i > 0)
                        {
                            /* Deduplication based on echo_buf[] */
                            if (SearchKeyInArr(echo_temp, i, echo_temp[i]) == 1)
                            {
                                freq_buf[i] = freq_buf[i] + 1.0;
                                continue;
                            }
                        }
                        break;
                    }
                }
            }

            Array.Reverse(freq_buf);

            FRA_sequence(ch, ref fra_setting, ref freq_buf, ref gain_buf, ref phase_buf,ref gain10Hz);

            /* --------------------
            * FRA sweep (High -> Low)
            * -------------------- */
            bool isStart = false;

            LogAction(ch, string.Format("Freq\tGain\tPhase"));

            for (int i = 0; i < fra_setting.test_point; i++)
            {
                //TODO : KKJ 26.01.26 csv로 뽑기위해 임시 포멧 변경 테스트후 삭제 요청
                LogAction(ch, string.Format("{0},{1},{2}", freq_buf[i], gain_buf[i], phase_buf[i]));
                if (!fullScanUse)
                {
                    if (!gmtest)
                    {
                        if (gain_buf[i] < 0 && !isStart)
                        {
                            isStart = true;
                        }
                        if (isStart)
                        {
                            if (gain_buf[i] >= 0)
                            {
                                SearchCnt = i;
                                break;
                            }
                        }

                    }
                    else
                    {
                        if (i >= 1)
                        {
                            if (phase_buf[i - 1] > 165 && phase_buf[i] < -165)
                            {
                                SearchCnt = i;
                                break;
                            }
                        }
                    }
                }
                else
                {
                    SearchCnt = fra_setting.test_point - 1;
                }
            }

            LogAction(ch, string.Format("Freq = 10, 10Hz Gain = {0}", gain10Hz));
            fra_result.freq10HzGain = gain10Hz;

            Thread.Sleep(100);
            LogAction(ch, string.Format("=================================================="));
            
            return 0;
        }

        private int SearchKeyInArr(double[] arr, int arrCapacity, double key)
        {
            int i;
            for (i = 0; i < arrCapacity; i++)
            {
                if (arr[i] == key)
                {
                    return 1;
                }
            }
            return 0;
        }

        private void FRA_sequence(int ch, ref sFRA_TestSetting fra_setting, ref double[] freq_buf, ref double[] gain_buf, ref double[] phase_buf,ref double gain10Hz)
        {
            // OIS evaluation case
            int slave = fra_setting.ois_slave_id;
            int Controlslave = fra_setting.ois_slave_id >> 1;

            int amp_value = fra_setting.amplitude;
            double gain_value, phase_value;
            set_slave_address(slave);
            set_setting_mode(Controlslave);
            set_amp (amp_value);
            // Slave address(X) : In case of 1C/1Dh, Slave address(Y) : In case of 9C/9Dh
            // Frequency : In case of 100Hz
            // Amplitude : In case of 60
            // Amplitude : Initial amp value 
            set_frequency((int)freq_buf[0]);

            FRA_mode_enable(Controlslave);

            var FRA_SettingMode = _i2cControl.ReadByte(Controlslave, 0x4C, 1);           // Frequency  : Initial frequency 
            var masking = (FRA_SettingMode & 0x08);
            // FRA mode check
            if ((FRA_SettingMode & 0x08) != 0x08)
            {
                FRA_mode_disable();
                LogAction(ch, string.Format("FRA Mode Fail"));
                LogAction(ch, string.Format($"FRA Setting Data :{FRA_SettingMode.ToString("X2")}"));
                return;
            }

            set_amp(amp_value);
            double delayTime = 0.0;
            LogAction(ch, string.Format("Freq\tGain\tPhase"));
            //_i2cControl.WriteByte(Controlslave, (int)RegisterMap7326.Mode, 1, (byte)0x00);
            for (int i = 0; i < freq_buf.Length; i++)
            {
                set_frequency((int)freq_buf[i]);

                if(i == 0)
                    delayTime = 5000 / freq_buf[i] + 10;
                else
                    delayTime = 1000 / freq_buf[i - 1] + 5000 / freq_buf[i] + 10;

                Thread.Sleep((int)delayTime);

                //게더링
                gain_value = read_gain_value();
                phase_value = read_phase_value();
                gain_buf[i] = gain_value;
                phase_buf[i] = phase_value;

                LogAction(ch, string.Format($"{freq_buf[i].ToString("F2")}\t{gain_value.ToString("F2")}\t{phase_value.ToString("F2")}"));
            }

            set_frequency(10);
            delayTime = (5000 / 10) + 10;
            Thread.Sleep((int)delayTime);
            gain10Hz = read_gain_value();

            FRA_mode_disable();
        }

        private void set_slave_address(int slave)
        {
            WriteByte(0x00, 0x01);   // reset FPGA
            WriteByte(0x00, 0x00);   // reset FPGA
            WriteByte(0x6F, (byte)slave);  // set target IC Slave Address(X)
        }

        private void set_setting_mode(int slave)
        {
            _i2cControl.WriteByte(slave, 0x02, 1, 0x40);   // Standby mode of IC
            Thread.Sleep(1);
            _i2cControl.WriteByte(slave, 0xAE, 1, 0x3B);   // Standby mode of IC
        }

        private void FRA_mode_enable(int slave)
        {
            WriteByte(0x56, 0x80);  // OFFSET
            WriteByte(0xAC, 0x01);
            Thread.Sleep(5);
            //for 1.0MHz communication
            WriteByte(0x54, 0x0A);
            WriteByte(0x55, 0x00);
            Thread.Sleep(5);
            _i2cControl.ReadByte(slave, 0x4C, 1);  // FRA mode enable check
            WriteByte(0xA8, 0xC5);
            Thread.Sleep(100);
        }

        private void FRA_mode_disable()
        {
            WriteByte(0xA8, 0x00);
            WriteByte(0xAF, 0xEE); //software reset for driver IC
            Thread.Sleep(1);
            WriteByte(0xAC, 0x00);
            Thread.Sleep(15);
        }

        private void set_amp(int amp_value)
        {
            int amp_value_MSB = (int)(amp_value / 4);
            int amp_value_LSB = (amp_value % 4) * 64;
            WriteByte(0x52, (byte)amp_value_MSB);
            WriteByte(0x53, (byte)amp_value_LSB);

        }
        private void set_frequency(int frequency_value)
        {
            int frequency_value_MSB = (int)(frequency_value / 128);
            int frequency_value_LSB = (frequency_value % 128) * 2;
            WriteByte(0x50, (byte)frequency_value_MSB);
            WriteByte(0x51, (byte)frequency_value_LSB);
        }

        private double read_gain_value()
        {
            int gain_value_1 = (int)((ReadByte(0x94)<<8) + ReadByte(0x95));
            int gain_value_2 = (int)ReadByte(0x96);
            double gain_value_dB = 20.0 * Math.Log10(((double)gain_value_1 * 256.0 + (double)gain_value_2) / 65536.0);
            return gain_value_dB; // unit: dB
        }

        private double read_phase_value()
        {
            double phase_value;
            phase_value = (double)((ReadByte(0x98)<<8) + ReadByte(0x99));
            phase_value /= 128.0;
            if (phase_value > 256)
                phase_value -= 512;
            return phase_value;  // unit :deg
        }

        private void Software_reset()
        {
            WriteByte(0x00, 0x01);  // reset command
            WriteByte(0x00, 0x00);  // reset release
            Thread.Sleep(10);
        }

        private void Check_date_code()
        {
            int jic_year;
            int jic_month;
            int jic_day;
            jic_year = ReadByte(0x05);  // Read Jic file Year
            jic_month = ReadByte(0x06);  // Read Jic file Month
            jic_day = ReadByte(0x07);  // Read Jic file Date
        }
    }
}
