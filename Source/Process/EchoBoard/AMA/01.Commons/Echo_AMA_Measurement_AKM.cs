using FZ4P.DriverIc.I2CBase.Interfaces;
using FZ4P.DriverIc.Interfaces;
using FZ4P.DriverIc.OISIC;
using System;
using System.Threading;

namespace FZ4P
{
    public enum AMA_MODE_AKM
    {
        SINEWAVE = 1,
        RINGING = 2,
    }
    public class Echo_AMA_Measurement_AKM : Ehco_BoardBase
    {
        private int TEST_LIMIT_CNT = 1;
        private byte DATA_SUCESS = 0xDC;
        private readonly Echo_AMA_ParamSet_AKM ParamSetExecutor = null;
        private readonly Action<int, string> _logAction;

        public Echo_AMA_Measurement_AKM(IOneTwoBytesDrivingIC function, IFRAFunction fRA, Action<int, string> LogAction)
            : base(function, fRA)
        {
            _logAction = LogAction;
            ParamSetExecutor = new Echo_AMA_ParamSet_AKM(function, fRA, LogAction);
        }
        public bool PollAmaStatus(int expectedStatus, int intervalMs = 100, int maxRetries = 50)
        {
            for (int i = 0; i < maxRetries; i++)
            {
                Thread.Sleep(intervalMs);
                var status = ReadByte((int)RegisterMapAMA.AMA_STATUS);

                if (status == expectedStatus) return true;
                if (status > 0xE0) return false;
            }
            return false;
        }
        public bool Echo_AMA_SineWave_Measurement(int ch, AMA_TestSetting_Params_AKM parmas, SineResult result)
        {
            byte[] sts_check = new byte[1] { 0x00 };
            byte[] err_list = new byte[1] { 0x00 };

            int totalCycles = parmas.Dummy_cycle_count + parmas.Measurement_cycle_count;
            int cycleMs = parmas.Frequency > 0 ? (int)(1000.0 / parmas.Frequency) * totalCycles : 1000;
            int waitMs = Math.Max(500, totalCycles * cycleMs);
            int slaveIDX = parmas.Target_slave_id_X;
            int slaveIDY = parmas.Target_slave_id_Y;

            int setSlaveIDX = parmas.Target_slave_id_X << 1;
            int setSlaveIDY = parmas.Target_slave_id_Y << 1;

            set_slave_address(setSlaveIDX, setSlaveIDY);

            ParamSetExecutor.SetParam(ch, parmas);

            bool statusSuccess = false;

            for (int currentCount = 0; currentCount < TEST_LIMIT_CNT; currentCount++)  // TEST_LIMIT_CNT
            {
                ParamSetExecutor.SetAMA_MODE(ch, AMA_MODE_AKM.SINEWAVE, true);

                AutoModeStart(cycleMs);
                AutoModeStop(1);

                ResetMode(2);

                ParamSetExecutor.SetAMA_MODE(ch, AMA_MODE_AKM.SINEWAVE, false);

                var NgCountX = ReadWord((int)RegisterMapAMA_AKM.AMA_SINERROR_MAX_X);
                var NgCountY = ReadWord((int)RegisterMapAMA_AKM.AMA_SINERROR_MAX_Y);

                result.NgCountX = NgCountX;
                result.NgCountY = NgCountY;

                statusSuccess = AutoTestErrorCheckeFlag(ch);

                if (statusSuccess)
                {
                    _logAction(ch, string.Format($"[echo_sinewave_measurement] Read OK (cnt={currentCount})"));
                    AutoTestErrorFlagClear(ch);
                    statusSuccess = true;
                    break;
                }
                else
                {
                    statusSuccess = false;
                    continue;
                }
            }
           
            return statusSuccess;
        }
        /// <summary>
        /// X,Y 두축 동시에 진행
        /// </summary>
        /// <param name="ch"></param>
        /// <param name="parmas"></param>
        /// <returns></returns>
        public SineResult SineWaveMeasurement(int ch, AMA_TestSetting_Params_AKM parmas)
        {
            var result = new SineResult();
            

            var seccess = Echo_AMA_SineWave_Measurement(ch, parmas, result);

            if (seccess)
            {
                _logAction(ch, string.Format("[echo_sinewave_measurement] PASS"));

                return result;
            }
            else
            {
                _logAction(ch, string.Format("[echo_sinewave_measurement] FAIL"));
                return result;
            }
        }

        public bool Echo_AMA_Ringing_Measurement(int ch, AMA_RingingSetting_Params_AKM parmas, RingingResult result)
        {
            byte[] sts_check = new byte[1] { 0x00 };
            byte[] err_list = new byte[1] { 0x00 };

            int slaveIDX = parmas.Target_slave_id_X << 1;
            int slaveIDY = parmas.Target_slave_id_Y << 1;

            int AutoDelay = parmas.Wsec + parmas.Metm+ 50;

            set_slave_address(slaveIDX, slaveIDY);

            ParamSetExecutor.SetParam(ch, parmas); //모드 선택은 Setparam 안에 정의되어있다.

            bool statusSuccess = false;

            for (int currentCount = 0; currentCount < TEST_LIMIT_CNT; currentCount++)
            {
                SetAutoModeRinging(2, true);
                AutoModeStart(AutoDelay);
                AutoModeStop(1);
                SetAutoModeRinging(2, false);

                var OKCountX = ReadByte((int)RegisterMapAMA_AKM.AMA_RD_RNG_OK_X);
                var OKCountY = ReadByte((int)RegisterMapAMA_AKM.AMA_RD_RNG_OK_Y);

                var XTime = CaculTime(parmas.Metm, parmas.Wsec, OKCountX);
                var YTime = CaculTime(parmas.Metm, parmas.Wsec, OKCountY);

                result.OkCountX = OKCountX;
                result.OkCountY = OKCountY;
                result.SettlingTimeX = XTime;
                result.SettlingTimeY = YTime;

                statusSuccess = AutoTestErrorCheckeFlag(ch);

                if (statusSuccess)
                {
                    _logAction(ch, string.Format($"[echo_ringing_measurement] Read OK (cnt={currentCount})"));
                    statusSuccess = true;
                    break;
                }
                else
                {
                    statusSuccess = false;
                    continue;
                }
            }
            
            return statusSuccess;
        }
        public RingingResult RingingMeasurement(int ch, AMA_RingingSetting_Params_AKM parmas)
        {
            var result = new RingingResult();

            var seccess = Echo_AMA_Ringing_Measurement(ch, parmas, result);

            if (seccess)
            {
                _logAction(ch, string.Format("[echo_Ringing_measurement] PASS"));
                return result;
            }
            else
            {
                _logAction(ch, string.Format("[echo_Ringing_measurement] FAIL"));
                return result;
            }
        }

        #region Private Methods
        private void set_slave_address(int slaveX,int slaveY)
        {
            WriteByte(0x00, 0x01);   // reset FPGA
            WriteByte(0x00, 0x00);   // reset FPGA
            WriteByte(0x6F, (byte)slaveX);  // set target IC Slave Address(X)
            WriteByte(0x89, (byte)slaveY);  // set target IC Slave Address(Y)
        }
        private void AutoModeStart(int ms)
        {
            WriteByte(0xA8, 0xC5);
            Thread.Sleep(ms);
        }
        private void AutoModeStop(int ms)
        {
            WriteByte(0xA8, 0x00);
            Thread.Sleep(ms);
        }

        private void ResetMode(int ms)
        {
            WriteByte(0xAD, 0x00);
            Thread.Sleep(ms);
        }
        private void SetAutoModeRinging(int ms, bool OnOff)
        {
            if (OnOff)
                WriteByte(0xAD, 0x23);
            else
                WriteByte(0xAD, 0x00);
            Thread.Sleep(ms);
        }
        private int CaculTime(int RNG_Met, int RNG_Wsec, int RNG_OK)
        {
            return RNG_Met + RNG_Wsec - RNG_OK;
        }
        private bool AutoTestErrorCheckeFlag(int ch)
        {
            var flg = ReadByte((int)RegisterMapAMA_AKM.AMA_ERROR_CHECK);
            if (flg == 0x00)
            {
                _logAction(ch, $"ErrorCheckFlg OK : [0x{flg.ToString("X2")}]");
                return true;
            }
            else
            {
                _logAction(ch, $"ErrorCheckFlg Fail : [0x{flg.ToString("X2")}]");
                return false;
            }
        }
        private void AutoTestErrorFlagClear(int ch)
        {
            WriteByte((int)RegisterMapAMA_AKM.AMA_BUFFER_CONTROL, 0xCE);
            _logAction(ch, $"ErrorFlag Clear");
        }
        #endregion

        //2byte Read ?? 연속 읽기가 안되어 오버라이드 함.
        protected override ushort ReadWord(int startAddress)
        {
            byte[] tmp = new byte[2] { 0x00, 0x00 };
            tmp[0] = ReadByte(startAddress);
            tmp[1] = ReadByte(startAddress + 1);

            var data = (tmp[0] << 4 | tmp[1] >> 4);
            _logAction(0, string.Format("[echo_measurement] {2}(REG 0x{1:X4}) = 0x{0:X4}", (ushort)data, (ushort)(startAddress << 8) + (startAddress + 1), "Read Word"));

            return (ushort)(data);
        }
    }
}
