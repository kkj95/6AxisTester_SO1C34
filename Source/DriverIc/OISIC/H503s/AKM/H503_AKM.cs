using FZ4P.DriverIc.I2CBase.Interfaces;
using FZ4P.DriverIc.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms.DataVisualization.Charting;

namespace FZ4P.DriverIc.OISIC.H503s.AKM
{
    public class H503_AKM : MCUH503
    {
        public H503_AKM(IOISFunction oISFunction, IOneTwoBytesDrivingIC controls) : base(oISFunction, controls)
        {

        }

        public override void SetI3CByPassMode(bool Onoff, AxisTypeDW axis) // 
        {
            int slaveId = GetAxisTypeID(axis);

            if (Onoff)
                _controls.WriteByte(slaveId, 0xD6, 1, 0x01);
            else
                _controls.WriteByte(slaveId, 0xD6, 1, 0x00);

            Process.Wait(500);
            //byte test =  _controls.ReadByte(slaveId, 0xD6, 1);

        }
        public override void SetH503WakeUp()
        { 

        }
        public override short GetI3CCheckBuffer(AxisTypeDW axisTypeDW, int bufferCheckType)
        {

            int slaveId = GetAxisTypeID(axisTypeDW);

            ushort readWord = 0x0000;
            if (bufferCheckType == 0)
                readWord = _controls.Read2Byte(slaveId, 0xD6, 1);
            else
                readWord = _controls.Read2Byte(slaveId, 0xD6, 1);

            var ReadData = (short)(readWord);

            return (short)ReadData;
            //return (short)0x00;
        }
        public override ushort GetVersionChecked(AxisTypeDW axisTypeDW)
        {
            int slaveId = GetAxisTypeID(axisTypeDW);
            var readWord = _controls.Read2Byte(slaveId, 0xD0, 1);

            return readWord;
        }
        
        public override void SetSWReset(bool OnOff,Action<int,string> addlog = null)
        {
            int slaveId = 0x4F;
            _controls.WriteByte(slaveId, 0x1E, 1, 0x01);
            addlog?.Invoke(0, $"H503_AKM SetSWReset OnOff : {OnOff} , slaveId : {slaveId:X2} , WriteByte : 0x1E , 0x01");
        }
        public override byte DriveICConnctChecked()
        {
            return 0x00;
        }
        public override void I3CStop()
        {
        }
    }
}
