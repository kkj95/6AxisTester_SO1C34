using FZ4P.DriverIc.I2CBase.Interfaces;
using FZ4P.DriverIc.Interfaces;
using FZ4P.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms.DataVisualization.Charting;
using FZ4P.Commons.Helper;

namespace FZ4P.DriverIc.OISIC
{
    public class AK7326_Ext : AK73XX , IAFunction , IOISFunction, IFRAFunction
    {
        private Action<int, string> _logAction;
        private readonly IOneTwoBytesDrivingIC _controls;

        public IOneTwoBytesDrivingIC Control { get => _controls; }
        public AK7326_Ext(Action<int, string> logAction , IOneTwoBytesDrivingIC controls)
        {
            _logAction = logAction;
            _controls = controls;
        }

        public override bool WriteArray(int ch, int slaveAddr, int memAddr, int memCnt, byte[] data, bool logAction = true)
        {
            bool result = base.WriteArray(ch, slaveAddr, memAddr, memCnt, data);
            string text = string.Join(",", data.Select(x => $"0x{x:X2}"));

            var fulldata = data;
            if (_logAction != null && logAction)
                _logAction(ch, $"Write : 0x{memAddr.ToString("X2")},0x{text}");

            return result;
        }
        public override bool ReadArray(int ch, int slaveAddr, int memAddr, int memCnt, byte[] data, bool logAction = true)
        {
            bool result = base.ReadArray(ch, slaveAddr, memAddr, memCnt, data);
            string text = string.Join(",", data.Select(x => $"0x{x:X2}"));

            if (_logAction != null && logAction)
                _logAction(ch, $"Read : 0x{memAddr.ToString("X2")},0x{text}");

            return result;
        }

        #region AF Function
        public int AF_Addr => base.AFSlaveAddr;

        public int AF_MID_CODE => 2048;

        public int AF_MIN_CODE => 0;

        public int AF_MAX_CODE => 4096;

        public void AFMove(int ch, int code)
        {
            int data = code << 4;
            byte[] buff = new byte[2] { (byte)(data >> 8), (byte)(data % 256) };

            Dln.WriteArray(ch, AFSlaveAddr, 0x00, 1, buff);
        }

        public void AFMoveOL(int ch, int code)
        {
            throw new NotImplementedException();
        }

        public void AFOnOff(int ch, bool isOn)
        {
            if(isOn)
                base.AK7314_Mode(ch, 1);
            else
                base.AK7314_Mode(ch, 0);
        }

        public void AFSleep(int ch)
        {
            throw new NotImplementedException();
        }

        public bool AF_ICReset(int ch)
        {
            //AFOnOff(ch, false);
            //Process.Wait(10);
            //AF_Memory_Update(ch, 5);
            //AFMove(ch, AF_MID_CODE);
            //AFOnOff(ch, true);
            //Process.AddLog(ch, $"AF was reset, 0x03 = 0x{Dln.ReadByte(ch, AF_Addr, 0x03, 1).ToString("x2")}");
            //return true;

            byte[] rbuf = new byte[1];
            Dln.WriteArray(ch, AFSlaveAddr, 0x02, 1, new byte[] { 0x40 });
            Thread.Sleep(100);
            Dln.WriteArray(ch, AFSlaveAddr, 0x03, 1, new byte[] { 0x10 });
            Thread.Sleep(150);
            Dln.ReadArray(ch, AFSlaveAddr, 0x4B, 1, rbuf);
            if ((byte)(rbuf[0] & 0x04) != 0x00)
            {
                _logAction(ch, "Store fail");
                return false;
            }
            Dln.WriteArray(ch, AFSlaveAddr, 0x02, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, AFSlaveAddr, 0x00, 1, new byte[] { 0x80, 0x00 });
            Thread.Sleep(100);
            return true;
        }

        public (int, int) AF_IC_Data(int ch)
        {
            throw new NotImplementedException();
        }

        public bool AF_Memory_Update(int ch, int mode)
        {
            return base.AK7314_memory_update(ch, (byte)mode);
        }

        public bool ChangeSlaveAddr(int ch)
        {
            throw new NotImplementedException();
        }

        public int ReadAFHall(int ch)
        {
            return base.ReadHall(ch, "AF");
        }

        public void AF_LinearityComp_Reset(int ch)
        {
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x30, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x31, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x32, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x33, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x34, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x35, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x36, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x37, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x38, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x39, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x3A, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x3B, 1, new byte[] { 0x00 });
            Dln.WriteArray(ch, this.AFSlaveAddr, 0x3C, 1, new byte[] { 0x00 });
        }
        #endregion

        #region OIS Function
        public int OIS_Addr => throw new NotImplementedException();         ///기존 DLN은 OIS Slave ID 가 1개였다... Register로 구분하는 방식.... 추가 삭제 예정...

        public int OISX_Addr { get; set; } = 0x0E;
        public int OISY_Addr { get; set; } = 0x4E;
        public int OISMCU_Addr { get; set; } = 0x4F;  // 0x9E 


        public int OIS_MIN_CODE { get; set; } = 0;
        public int OIS_MID_CODE { get; set; } = 4095;
        public int OIS_MAX_CODE { get; set; } = 8191;

        public void SettingMode(int axis)
        {
            var SlaveID = (byte)(GetAxisTypeID((AxisTypeDW)axis) << 1);

            // 축 선택
            _controls.WriteByte(OISMCU_Addr, 0x80, 1, SlaveID);

            // Setting Mode ON
            _controls.WriteByte(OISMCU_Addr, 0x81, 1, 0xAE);
            _controls.WriteByte(OISMCU_Addr, 0x82, 1, 0x3B);
            _controls.WriteByte(OISMCU_Addr, 0x83, 1, 0x00);
            _controls.WriteByte(OISMCU_Addr, 0x84, 1, 0x01);

            var sw = System.Diagnostics.Stopwatch.StartNew();

            while (_controls.ReadByte(OISMCU_Addr, 0x84, 1) != 0x00)
            {
                if (sw.ElapsedMilliseconds >= 100)
                    throw new TimeoutException("Setting Mode Timeout");

                Thread.Sleep(1);
            }
        }

        public void LiearCompWrite_New(int axis, List<int> CompValue)
        {
            var SlaveID = (byte)(GetAxisTypeID((AxisTypeDW)axis) << 1);
            //var SlaveID = (byte)(GetAxisTypeID((AxisTypeDW)axis) << 1);

            //var mcu = (GetAxisTypeID(AxisTypeDW.MCU);

            // Setting Mode ON
            _controls.WriteByte(OISMCU_Addr, 0x81, 1, 0xAE);
            _controls.WriteByte(OISMCU_Addr, 0x82, 1, 0x3B);
            _controls.WriteByte(OISMCU_Addr, 0x83, 1, 0x00);
            _controls.WriteByte(OISMCU_Addr, 0x84, 1, 0x01);

            // 축 선택
            _controls.WriteByte(OISMCU_Addr, 0x80, 1, (byte)SlaveID);

            CompValue.ForEach((value, index) =>
            {
                // Write할 Driver IC Register 지정
                _controls.WriteByte(OISMCU_Addr, 0x81, 1,
                    (byte)((int)RegisterMap7326.START_LINEARCOMP_REIGSTER_MCU + index));

                // Write할 Data 지정
                _controls.WriteByte(OISMCU_Addr, 0x82, 1, (byte)value);
                _controls.WriteByte(OISMCU_Addr, 0x83, 1, 0x00);

                // 1 Byte Write 명령 실행
                _controls.WriteByte(OISMCU_Addr, 0x84, 1, 0x01);

                // Write 완료 대기
                var sw = System.Diagnostics.Stopwatch.StartNew();

                while (_controls.ReadByte(OISMCU_Addr, 0x84, 1) != 0x00)
                {
                    if (sw.ElapsedMilliseconds >= 100)
                    {
                        throw new TimeoutException("MCU LinComp Write Timeout");
                    }

                    Thread.Sleep(1);
                }
            });
        }

        public bool LiearCompRead_New(int ch, int axis, List<int> CompValue, ref int[] readCompvalue)
        {
            bool bResult = true;

            var SlaveID = (byte)(GetAxisTypeID((AxisTypeDW)axis) << 1) ;
            var mcu = GetAxisTypeID(AxisTypeDW.MCU);

            readCompvalue = new int[CompValue.Count];

            for (int i = 0; i < CompValue.Count; i++)
            {
                int addr = (int)RegisterMap7326.START_LINEARCOMP_REIGSTER_MCU + i;

                // 축 선택
                _controls.WriteByte(mcu, 0x80, 1, (byte)SlaveID);

                // 읽을 Register 지정
                _controls.WriteByte(mcu, 0x81, 1, (byte)addr);

                _controls.WriteByte(mcu, 0x82, 1, 0x00);
                _controls.WriteByte(mcu, 0x83, 1, 0x00);

                // 1 Byte Read 명령 실행
                _controls.WriteByte(mcu, 0x84, 1, 0x10);

                // Read 완료 대기
                var sw = System.Diagnostics.Stopwatch.StartNew();

                while (_controls.ReadByte(mcu, 0x84, 1) != 0x00)
                {
                    if (sw.ElapsedMilliseconds >= 100)
                        return false;

                    Thread.Sleep(1);
                }

                // Data 읽기
                readCompvalue[i] = _controls.ReadByte(mcu, 0x85, 1);

                // Write Data와 Read Data 비교
                if (CompValue[i] != readCompvalue[i])
                {
                    bResult = false;
                }
            }

            return bResult;
        }

        public bool Store(int ch, int axis)
        {
            var SlaveID = GetAxisTypeID((AxisTypeDW)axis);
            

            // 축 선택
            _controls.WriteByte(OISMCU_Addr, 0x80, 1, (byte)SlaveID);

            // STOMEM Register 지정
            _controls.WriteByte(OISMCU_Addr, 0x81, 1, 0x03);

            // STOMEM Data 지정
            _controls.WriteByte(OISMCU_Addr, 0x82, 1, 0x04);
            _controls.WriteByte(OISMCU_Addr, 0x83, 1, 0x00);

            // 1 Byte Write 실행
            _controls.WriteByte(OISMCU_Addr, 0x84, 1, 0x01);

            // MCU 명령 완료 대기
            var sw = System.Diagnostics.Stopwatch.StartNew();

            while (_controls.ReadByte(OISMCU_Addr, 0x84, 1) != 0x00)
            {
                if (sw.ElapsedMilliseconds >= 100)
                    return false;

                Thread.Sleep(1);
            }

            // EEPROM 저장 대기 (업체 지정)
            Thread.Sleep(150);

            return true;
        }

        public void LiearCompWrite(int axis, List<int> CompValue)
        {
            var SlaveID = GetAxisTypeID((AxisTypeDW)axis);

            CompValue.ForEach((value, index) =>
            {
                _controls.WriteByte(SlaveID, (int)RegisterMap7326.START_LINEARCOMP_REIGSTER+index, 1, (byte)(value));
            });
        }
        public byte LiearCompEnable(int axis, bool enable)
        {
            throw new NotImplementedException();
        }

        public void OISICReset(int ch)
        {
            throw new NotImplementedException();
        }

        public void OISMove(int ch, int Xcode, int Ycode)
        {
            var moveX = Xcode << 3;
            var moveY = Ycode << 3;

            var targetBufferX1 = (moveX >> 8) & 0xFF;
            var targetBufferX2 = (moveX) & 0xFF;

            var targetBufferY1 = (moveY >> 8) & 0xFF;
            var targetBufferY2 = (moveY) & 0xFF;

            _controls.WriteByte( OISX_Addr, (int)RegisterMap7326.Target, 1, (byte)targetBufferX1);
            _controls.WriteByte( OISX_Addr, (int)RegisterMap7326.Target1, 1, (byte)targetBufferX2);

            _controls.WriteByte( OISY_Addr, (int)RegisterMap7326.Target, 1, (byte)targetBufferY1);
            _controls.WriteByte( OISY_Addr, (int)RegisterMap7326.Target1, 1, (byte)targetBufferY2);
        }

        public void OISMove_MCU(int ch, int Xcode, int Ycode)
        {
            var moveX = Xcode << 3;
            var moveY = Ycode << 3;

            var targetBufferX1 = (moveX >> 8) & 0xFF;
            var targetBufferX2 = (moveX) & 0xFF;

            var targetBufferY1 = (moveY >> 8) & 0xFF;
            var targetBufferY2 = (moveY) & 0xFF;

            var SlaveXID = (byte)OISX_Addr << 1;

            var SlaveYID = (byte)OISY_Addr << 1;

            _controls.WriteByte(OISMCU_Addr, 0x80, 1, (byte)SlaveXID);  // MCU X축 선택

            if ((byte)SlaveXID != _controls.ReadByte(OISMCU_Addr, 0x80, 1))  // 디버깅용 끝나면 지울것
            {
                return;
            }

            _controls.WriteByte(OISMCU_Addr, 0x81, 1, (int)RegisterMap7326.Target);  // MCU 레지스트 지정

            _controls.WriteByte(OISMCU_Addr, 0x82, 1, (byte)targetBufferX1);  // 구동
            _controls.WriteByte(OISMCU_Addr, 0x83, 1, (byte)targetBufferX2);  // 구동

            _controls.WriteByte(OISMCU_Addr, 0x84, 1, 0x02);  // 실행

            var swX = System.Diagnostics.Stopwatch.StartNew();

            while (_controls.ReadByte(OISMCU_Addr, 0x84, 1) != 0x00)
            {
                if (swX.ElapsedMilliseconds >= 100)
                {
                    throw new TimeoutException("MCU OIS Move Timeout");
                }

                Thread.Sleep(1);
            }

            _controls.WriteByte(OISMCU_Addr, 0x80, 1, (byte)SlaveYID);  // MCU Y축 선택

            if ((byte)SlaveYID != _controls.ReadByte(OISMCU_Addr, 0x80, 1))  // 디버깅용 끝나면 지울것
            {
                return;
            }

            _controls.WriteByte(OISMCU_Addr, 0x81, 1, (int)RegisterMap7326.Target);  // MCU 레지스트 지정

            _controls.WriteByte(OISMCU_Addr, 0x82, 1, (byte)targetBufferY1);  // 구동
            _controls.WriteByte(OISMCU_Addr, 0x83, 1, (byte)targetBufferY2);  // 구동

            _controls.WriteByte(OISMCU_Addr, 0x84, 1, 0x02);  // 실행

            var swY = System.Diagnostics.Stopwatch.StartNew();

            while (_controls.ReadByte(OISMCU_Addr, 0x84, 1) != 0x00)
            {
                if (swY.ElapsedMilliseconds >= 100)
                {
                    throw new TimeoutException("MCU OIS Move Timeout");
                }

                Thread.Sleep(1);
            }

        }

        public void OISMoveOL(int ch, int axis, int code)
        {
            throw new NotImplementedException();
        }

        public void OISOnOff(int ch, bool isOn)
        {
            if (isOn)
            {
                _controls.WriteByte(OISX_Addr, (int)RegisterMap7326.PID_Param_Load, 1, 0x01);

                _controls.WriteByte( OISX_Addr, (int)RegisterMap7326.Mode, 1, 0x00 );
                _controls.WriteByte( OISY_Addr, (int)RegisterMap7326.Mode, 1, 0x00 );
            }
            else
            {
                _controls.WriteByte( OISX_Addr, (int)RegisterMap7326.Mode, 1, 0x40 );
                _controls.WriteByte( OISY_Addr, (int)RegisterMap7326.Mode, 1, 0x40 );
            }
        }

        public void OISOnOff_MCU(int ch, bool isOn)
        {
            
            if (isOn)
            {
                _controls.WriteByte(OISMCU_Addr, 0x00, 1, 0x3D);
                //Thread.Sleep(20);
                //var bribgecheck = _controls.ReadByte(OISMCU_Addr, 0x00, 1);
            }
            else
            {
                _controls.WriteByte(OISMCU_Addr, 0x1E, 1, 0x01);
            }
        }

        public void OISReset(int ch, int axis, bool OnOff)
        {
            throw new NotImplementedException();
        }

        public bool OIS_StausCheck(int ch, byte res1, byte res2)
        {
            throw new NotImplementedException();
        }

        public bool OIS_StausCheck(int ch, int memAddr, byte res1, byte res2)
        {
            throw new NotImplementedException();
        }
        public short ReadOISHall_New(int ch, int axis, int mode)
        {
            short ReadData = 0x0000;

            var SlaveID = (byte)(GetAxisTypeID((AxisTypeDW)axis) << 1);


            _controls.WriteByte(OISMCU_Addr, 0x80, 1, SlaveID);
            _controls.WriteByte(OISMCU_Addr, 0x81, 1, (byte)RegisterMap7326.POSITION_READ_LOW);
            //_controls.WriteByte(OISMCU_Addr, 0x82, 1, 0x00);
            //_controls.WriteByte(OISMCU_Addr, 0x83, 1, 0x00);
            _controls.WriteByte(OISMCU_Addr, 0x84, 1, 0x20);


            var sw = System.Diagnostics.Stopwatch.StartNew();

            while (_controls.ReadByte(OISMCU_Addr, 0x84, 1) != 0x00)
            {
                if (sw.ElapsedMilliseconds >= 100)
                {
                    throw new TimeoutException("MCU Hall Low Read Timeout");
                }

                Thread.Sleep(1);
            }

            var Low = _controls.ReadByte(OISMCU_Addr, 0x85, 1);
            var High = _controls.ReadByte(OISMCU_Addr, 0x86, 1);


            var Wrod = (High << 8) | Low;

            ReadData = (short)(Wrod >> 3);

            return ReadData;
        }

        public short ReadOISHall(int ch, int axis, int mode)
        {
            short ReadData = 0x0000;

            int SlaveID = GetAxisTypeID((AxisTypeDW)axis);
            var Wrod = _controls.Read2Byte(SlaveID, (int)RegisterMap7326.POSITION_READ_LOW, 1);
            ReadData = (short)(Wrod >> 3);

            return (short)ReadData;
        }

        public void PID_Load(int axis)
        {
            int SlaveID = GetAxisTypeID((AxisTypeDW)axis);
            _controls.WriteByte(SlaveID, (int)RegisterMap7326.PID_Param_Load, 1, (byte)0x01);
        }

        public bool ReadModeRegister(int axis, byte sourceByte)
        {
            int SlaveID = GetAxisTypeID((AxisTypeDW)axis);
            var targetValue = _controls.ReadByte(SlaveID, (int)RegisterMap7326.STORE_PROD_ID, 1);

            if (sourceByte == targetValue)
                return true;
            else
                return false;
        }

        public List<int> GetOISHallCal(int axis)
        {
            List<int> HallCal = new List<int>();

            int SlaveID = GetAxisTypeID((AxisTypeDW)axis);
            
            var pcal = (_controls.ReadByte(SlaveID, (int)RegisterMap7326.HallCal_PCal_Low, 1) << 8)
                        + (_controls.ReadByte(SlaveID, (int)RegisterMap7326.HallCal_PCal_Low + 1, 1));
            var ncal = (_controls.ReadByte(SlaveID, (int)RegisterMap7326.HallCal_NCal_Low, 1) << 8)
                        + (_controls.ReadByte(SlaveID, (int)RegisterMap7326.HallCal_NCal_Low + 1, 1));

            HallCal.Add(pcal);
            HallCal.Add(ncal);
            
            return HallCal;
        }
        public bool SetManualDrvModeXY(int ch, int MidCodeX, int MidCodeY)
        {
            OISMove(ch, MidCodeX, MidCodeY);
            return true;
        }
        private void SettingMode(int ch, int axis, bool OnOff)
        {
            var slaveID = GetAxisTypeID((AxisTypeDW)axis);
            if (OnOff)
            {
                if (!Dln.WriteArray(ch, slaveID, 0xAE, 1, new byte[] { 0x3B })) return;
                    _logAction(ch, string.Format("Setting Mode = Write Mem : 0x{0:X2} XData : 0x{1:X2}", 0xAE, 0x3B));
            }
            else
            {
                if (!Dln.WriteArray(ch, slaveID, 0xAE, 1, new byte[] { 0x00 })) return;
                    _logAction(ch, string.Format("Setting Mode = Write Mem : 0x{0:X2} XData : 0x{1:X2}", 0xAE, 0x3B));
            }
        }
        public bool SetStore(int axis)
        {
            var slaveID = GetAxisTypeID((AxisTypeDW)axis);
            bool bResult = true;
            try
            {
                SettingMode(0, axis, true);
                Thread.Sleep(50);
                Dln.WriteByte(0, slaveID, (int)RegisterMap7326.STORE_PROD_ID, 1, (byte)0x01);
                Thread.Sleep(200);
                _logAction(0, string.Format("Store Memory = Write Mem : 0x{0:X2} Data : 0x{1:X2}", 0x03, 0x01));
            }
            catch
            {
                bResult = false;
            }

            return bResult;
        }
        public void Set_PT(int axis, bool OnOff)
        {
            var SlaveID = GetAxisTypeID((AxisTypeDW)axis);

            if (!OnOff)
            {
                _controls.WriteByte(SlaveID, (int)RegisterMap7326.PT_REGISTER, 1, 0x3B);
            }
            else
            {
                _controls.WriteByte(SlaveID, (int)RegisterMap7326.PT_REGISTER, 1, 0x00);
            }
        }
        #endregion

        #region FRA Function

        public void FRA_Echoboard_StartStop(int ch, StartStopType type)
        {
            throw new NotImplementedException();
        }

        public void AMA_Echoboard_StartStop(int ch, StartStopType type)
        {
            throw new NotImplementedException();
        }

        public bool Echo_Board_WhoAmI(int ch)
        {
            throw new NotImplementedException();
        }

        public void Echo_Board_SetParameter(Echo_ParamBase param)
        {
            if (param is AMA_TestSetting_Params amaparam)
            {
                set_setting_mode(amaparam.Target_slave_id_X);
            }
        }

        public void Echo_Board_Select_Ch(int ch)
        {
            throw new NotImplementedException();
        }

        public double GetCurrent(int axis)
        {
            //throw new NotImplementedException();
            return 0.0;
        }

        public void Set_FRA_I2C_Speed()
        {
            throw new NotImplementedException();
        }

        public void Set_Control_Freq(ControlFreqMode controlFreqMode)
        {
            throw new NotImplementedException();
        }

        #endregion

        private int GetAxisTypeID(AxisTypeDW axisType)
        {
            int SlaveID = -1;
            switch (axisType)
            {
                case AxisTypeDW.AxisX:
                    SlaveID = OISX_Addr;
                    break;
                case AxisTypeDW.AxisY:
                    SlaveID = OISY_Addr;
                    break;
                case AxisTypeDW.AxisZ:
                    SlaveID = AF_Addr;
                    break;
                case AxisTypeDW.MCU:
                    SlaveID = OISMCU_Addr;
                    break;
                default:
                    throw new Exception("Type Not Difined Error");
            }

            return SlaveID;
        }

        public void Set_init()
        {
            throw new NotImplementedException();
        }

        private void set_setting_mode(int slave)
        {
            _controls.WriteByte(slave, (int)RegisterMap7326.Mode, 1, 0x40);  // Standby mode of IC
            Thread.Sleep(1);
            _controls.WriteByte(slave, (int)RegisterMap7326.PT_REGISTER, 1, 0x3B);  // set setting mode of IC
        }

        private void FRA_mode_enable(char slave)
        {
            _controls.WriteByte(0x28, 0x56, 1, 0x80);  // OFFSET
            _controls.WriteByte(0x28, 0xAD, 1, 0x02);
            Thread.Sleep(5);

            //for 1.0MHz communication
            _controls.WriteByte(0x28, 0x54, 1, 0x0A);
            _controls.WriteByte(0x28, 0x55, 1, 0x00);
            Thread.Sleep(5);

            _controls.ReadByte(slave, 0x4C, 1);  // FRA mode enable check

            _controls.WriteByte(0x28, 0xA8, 1, 0xC5);
            Thread.Sleep(100);
        }

        private void FRA_mode_disable()
        {
            _controls.WriteByte(0x28, 0xA8, 1, 0x00);
            _controls.WriteByte(0x28, 0xAF, 1, 0xEE); //software reset for driver IC
            Thread.Sleep(1);
            _controls.WriteByte(0x28, 0xAD, 1, 0xFF);
            Thread.Sleep(15);
        }

        void set_amp(int amp_value)
        {
            int amp_value_MSB = (int)(amp_value / 4);
            //int amp_value_LSB = mod(amp_value, 4) * 64;
            int amp_value_LSB = (amp_value % 4) * 64;
            //??
            //I2C_write_2byte(0x28, 0x52, amp_MSB, amp_LSB);
        }

        double read_gain_value()
        {
            int gain_value_1 = _controls.ReadByte(0x28, 0x94, 1);
            int gain_value_2 = _controls.ReadByte(0x28, 0x96, 1);
            //gain_value_dB = 20 * log10 * (((double)gain_value_1 * 256.0 + (double)gain_value_2) / 65536.0);
            double gain_value_dB = 20.0 * Math.Log10( ((double)gain_value_1 * 256.0 + (double)gain_value_2) / 65536.0 );
            return gain_value_dB; // unit: dB
        }
        double read_phase_value()
        {
            double phase_value;
            phase_value = (double)((_controls.ReadByte(0x28, 0x98, 1)<<8) + _controls.ReadByte(0x28, 0x99, 1));
            phase_value /= 128.0;
            if (phase_value > 256)
                phase_value -= 512;
            return phase_value;  // unit :deg
        }
        void Software_reset()
        {
            _controls.WriteByte(0x28, 0x00, 1, 0x01);  // reset command
            _controls.WriteByte(0x28, 0x00, 1,0x00);  // reset release
            Thread.Sleep(10);
        }
        void Check_date_code()
        {
            int jic_year;
            int jic_month;
            int jic_day;
            jic_year = _controls.ReadByte(0x28, 0x05, 1);  // Read Jic file Year
            jic_month = _controls.ReadByte(0x28, 0x06, 1);  // Read Jic file Month
            jic_day = _controls.ReadByte(0x28, 0x07, 1);  // Read Jic file Date
        }
    }
}
