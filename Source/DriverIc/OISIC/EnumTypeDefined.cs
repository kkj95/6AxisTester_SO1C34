using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FZ4P.DriverIc.OISIC
{
    public enum StartStopType
    { Stop, Start, Ready }
    public enum OperationTypeDW
    {
        StandbyMode = 0,
        SleepMode = 1,
        ClosedMode = 2,
        OpenMode = 3,
    }

    public enum AxisTypeDW
    {
        AxisX = 0,
        AxisY = 1,
        AxisZ = 2,
        MCU = 3,

    }

    public enum RegisterMap7326
    {
        Target = 0x00,                      //무브
        Target1 = 0x01,                     //무브1
        Mode = 0x02,                        //Operation 모드
        STORE_PROD_ID = 0x03,               //저장 관련
        HallCal_PCal_Low = 0x04,            //HallCal Pcal 값인것 같다..?? double byte 단위
        HallCal_NCal_Low = 0x06,            //HallCal Ncal 값인것 같다..?? double byte 단위

        POSITION_READ_LOW = 0x84,           //ReadHall??
        POSITION_READ_HIGH = 0x85,          //ReadHall??

        START_LINEARCOMP_REIGSTER_MCU = 0x2A,   // Linear Compensation 시작 레지스터
        START_LINEARCOMP_REIGSTER = 0x2C,   // Linear Compensation 시작 레지스터

        PT_REGISTER = 0xAE,             // 동운의 PT와 같은 세팅 모드로 들어가는 모드
        PID_Param_Load = 0xD3,          // PID Parameter Load

        //MCU = 0x9E,
    }

    public enum RegisterMapDW9836N
    {
        Target = 0x00,                 //무브
        Target1 = 0x01,                 //무브1
        Mode = 0x02,                    //Operation 모드
        STORE_PROD_ID = 0x03,           //저장 관련
        SWREST = 0x04,                  // Software Reset
        IC_INFO = 0x21,                 // IC정보
        PCAL_LOW = 0x40,                // PCAL 
        NCAL_LOW = 0x42,                //NCAL 
        //PID 0x44~0x83 0x7F제외
        POSITION_READ_LOW = 0x84,       //ReadHall??
        POSITION_READ_HIGH = 0x85,       //ReadHall??
        IOUT_CURRENT_LOW = 0x86,        // Current_Low
        IOUT_CURRENT_HIGH = 0x87,       // Current_High
        IOUT_CURRENTDAC_LOW = 0x8E,        // CurrentDAC_Low
        IOUT_CURRENTDAC_HIGH = 0x8F,       // CurrentDAC_High
        //PID
        //FREACCESS
    }

    public enum RegisterMapPIDDW9836N
    {
        PCAL = 0x46,
        NCAL = 0x47,
    }

    public enum ControlFreqMode
    {
        Freq5KHz = 0,
        Freq10KHz = 1,
        Freq15KHz = 2,
    }

    public enum RegisterMapFRA
    {
        BOARD_INFO = 0x00,
        FRA_START = 0x01,
        STATUS = 0x02,
        FRA_MODE = 0x03,
        AMPLITUDE_H = 0x04,
        AMPLITUDE_L = 0x05,
        OFFSET_H = 0x06,
        OFFSET_L = 0x07,
        REG_INIT = 0x08,
        ERROR_CODE = 0x09,
        FRA_POINT_H = 0x0A,
        FRA_POINT_L = 0x0B,
        START_FREQ_H = 0x0C,
        START_FREQ_L = 0x0D,
        END_FREQ_H = 0x0E,
        END_FREQ_L = 0x0F,
        TARGET_POS_H = 0x10,
        TARGET_POS_L = 0x11,
        I2C_CH = 0x12,
        FRA_CTRLER = 0x13,
        TARGET_WAIT_CYCLE = 0x14,
        TARGET_WAIT_TIME = 0x15,
        TARGET_POS2_H = 0x16,
        TARGET_POS2_L = 0x16,

        FRA_RESULT_FREQUENCY_H = 0x20,
        FRA_RESULT_FREQUENCY_L = 0x21,
        FRA_RESULT_MAGNITUDE_H = 0x22,
        FRA_RESULT_MAGNITUDE_L = 0x23,
        FRA_RESULT_PHASE_H = 0x24,
        FRA_RESULT_PHASE_L = 0x25,

        CONTROL_FREQ = 0x2F,

        TARGET_SLAVE_ADDR = 0x30,
        TARGET_DEVICE = 0x31,
        LOD_ENABLE = 0x32,
        I2C_CH1_AVDD = 0x33,
        I2C_CH1_IOVDD= 0x34,
        I2C_CH2_AVDD = 0x35,
        I2C_CH2_IOVDD = 0x36,
        I2C_CH1_SPEED = 0x37,
        I2C_CH2_SPEED = 0x38,
        CURRENT_SET_WRITE = 0x39,
        CURRENT_SET_READ = 0x40,

        AMP_MODE = 0xE1,
        FRA_I2C_SPEED = 0xE2,

        VERSION_MAJOR = 0xF2,
        VERSION_MINOR = 0xF3,

        INIT = 0xFF,
    }

    public enum RegisterMapAMA
    {
        AMA_RINGING_SCALE = 0x6C,
        AMA_RINGING_OIS_MEASURE = 0xE9,

        AMA_START = 0x70,
        AMA_STATUS = 0x71,
        AMA_MODE = 0x72,
        AMA_CLK_DIV = 0x73,
        AMA_ADDR_0 = 0x74,
        AMA_ADDR_1 = 0x75,
        AMA_ADDR_2 = 0x76,
        AMA_ADDR_3 = 0x77,
        AMA_ADDR_NUM = 0x78,
        AMA_ID_X = 0x7D,
        AMA_ID_Y = 0x7E,
        AMA_ID_Z = 0x7F,
        AMA_OIS_NUM= 0x80,
        AMA_Z_NUM = 0x81,
        AMA_RINGING_ENDPOS = 0x8A,
        AMA_RINGING_STARTPOS = 0x8B,
        AMA_RINGING_STARTTIME = 0x8C,
        AMA_RINGING_ENDTIME = 0x8D,
        AMA_RINGING_THD = 0x8E,
        AMA_RINGING_OK_X_1 = 0x8F,
        AMA_RINGING_OK_X_2 = 0x90,
        AMA_RINGING_OK_X_3 = 0x91,
        AMA_RINGING_OK_X_4 = 0x92,
        AMA_RINGING_OK_Y_1 = 0x93,
        AMA_RINGING_OK_Y_2 = 0x94,
        AMA_RINGING_OK_Y_3 = 0x95,
        AMA_RINGING_OK_Y_4 = 0x96,

        AMA_SINEWAVE_FREQ = 0x97,
        AMA_SINEWAVE_AMP = 0x98,
        AMA_SINEWAVE_THD = 0x99,
        AMA_SINEWAVE_FIXED_CYCLE = 0x9A,
        AMA_SINEWAVE_DUMMY_CYCLE = 0x9B,
        AMA_SINEWAVE_ERRCNT_X_H = 0x9C,
        AMA_SINEWAVE_ERRCNT_X_L = 0x9D,
        AMA_SINEWAVE_ERRCNT_Y_H = 0x9E,
        AMA_SINEWAVE_ERRCNT_Y_L = 0x9F,

        SINE_WAVEX_MAX_H = 0xA8,
        SINE_WAVEX_MAX_L = 0xA9,
        SINE_WAVEY_MAX_H = 0xAA,
        SINE_WAVEY_MAX_L = 0xAB,

        MG_RESET_1 = 0xAC,
        MG_RESET_2 = 0xAD,
        MG_RESET_3 = 0xAE,
        MG_RESET_4 = 0xAF,
        MG_RESET_5 = 0xB0,

        SINE_WAVEX_NG_1 = 0xA0,
        SINE_WAVEX_NG_2 = 0xA1,
        SINE_WAVEX_NG_3 = 0xA2,
        SINE_WAVEX_NG_4 = 0xA3,

        SINE_WAVEY_NG_1 = 0xA4,
        SINE_WAVEY_NG_2 = 0xA5,
        SINE_WAVEY_NG_3 = 0xA6,
        SINE_WAVEY_NG_4 = 0xA7,

        AMA_RINGING_ENDPOS_Y = 0xEA,
        AMA_RINGING_STARTPOS_Y = 0xEB,
    }

    public enum RegisterMapAMA_AKM
    {
        AMA_COS_AMP = 0x3E,

        AMA_Threshold = 0x60,
        AMA_CNT_ERR = 0x61,
        AMA_Freq = 0x62,
        AMA_Sin_AMP = 0x63,
        AMA_CYCL = 0x64,

        AMA_RINGING_THD= 0x65,
        AMA_RINGING_STVT = 0x66,
        AMA_RINGING_METM = 0x68,
        AMA_RINGING_WSEC = 0x69,


        AMA_ERROR_CHECK = 0x6E,

        AMA_RD_RNG_OK_X = 0x9C,
        AMA_RD_RNG_OK_Y = 0x9D,

        AMA_MODE = 0xAD,
        AMA_BUFFER_CONTROL = 0xAD,

        AMA_SINERROR_MAX_X = 0xE4,
        AMA_SINERROR_MAX_Y = 0xE6,
    }
}
