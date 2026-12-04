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
    public class Echo_AMA_ParamSet_AKM : Ehco_BoardBase
    {
        private int _slaveID = 0x00;
        private readonly Action<int, string> _logAction;
        public Echo_AMA_ParamSet_AKM(IOneTwoBytesDrivingIC function, IFRAFunction fRA, Action<int, string> LogAction) :
            base(function, fRA)
        {
            _logAction = LogAction;
        }

        public void SetAMA_MODE(int ch, AMA_MODE_AKM mode,bool OnOff)
        {
            if (OnOff)
            {
                //0x53 : X,Y
                //0x52 : Y
                //0x51 : X
                SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_MODE, 0x53, "AMA_SINE_MODE");
            }
            else
            {
                SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_MODE, 0x00, "AMA_SINE_MODE");
            }
        }

        #region override 메서드 파라미터 세팅
        /// <summary>
        /// AKM Sine Tester
        /// </summary>
        /// <param name="ch"></param>
        /// <param name="_parma"></param>
        public void SetParam(int ch, AMA_TestSetting_Params_AKM _parma)
        {
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_Threshold, _parma.Threshold, "AMA_Threshold");
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_CNT_ERR, 0, "AMA_CNT_ERR");
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_Freq, _parma.Frequency, "AMA_FREQ");
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_Sin_AMP, _parma.Amplitude, "AMA_Sin_AMP");
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_COS_AMP, _parma.Amplitude, "AMA_Cos_AMP");
            var cycle = (_parma.Dummy_cycle_count * 16) + _parma.Measurement_cycle_count;
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_CYCL, cycle, "AMA_CYCL");
        }
        /// <summary>
        /// AKM Ringing Tester
        /// </summary>
        /// <param name="ch"></param>
        /// <param name="_parma"></param>
        public void SetParam(int ch, AMA_RingingSetting_Params_AKM _parma)
        {
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_RINGING_THD, _parma.Threshold, "AMA_Threshold");
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_RINGING_STVT, _parma.Start_position, "AMA_ID_START_POSITION");
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_RINGING_METM, _parma.Metm, "AMA_METM");
            SetToWriteAKM(ch, RegisterMapAMA_AKM.AMA_RINGING_WSEC, _parma.Wsec, "AMA_WSEC");
        }
        #endregion

        public void SET_MG(int ch)
        {
        }

        public void SetErrorCount(int ch, int aixs, int iCount)
        {
        }

        private void SetToWriteAKM(int ch, RegisterMapAMA_AKM amaRegister, int data, string registerName)
        {
            byte[] u08_dat1 = new byte[1] { 0x00 };
            var v = (byte)data;
            if (data != -1)
            {
                WriteByte((int)amaRegister, (byte)(data));
                Thread.Sleep(10);
                u08_dat1[0] = ReadByte((int)amaRegister);
                _logAction(ch, string.Format("[echo_measurement] {2}(REG 0x{1:X2}) = 0x{0:X2}", u08_dat1[0], (byte)amaRegister, registerName));
            }
        }
    }
}

