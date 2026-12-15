using App.CoreModules.Logs.Serilog;
using FZ4P.DriverIc.I2CBase;
using FZ4P.DriverIc.OISIC;
using FZ4P.DriverIc.OISIC.H503s.AKM;
using FZ4P.DriverIc.OISIC.H503s.DongWoon;
using FZ4P.UI;
using ProgramUpdate.Shared.NamedPipes;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.IO.Pipes;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;

namespace FZ4P
{
    public static class STATIC
    {
        public static FVision fVision = new FVision();
        public static F_Manage fManage = new F_Manage();
        public static F_Start fStart = new F_Start();
        public static F_Motion fMotion = new F_Motion();
        public static HandlerConnection TcpConn = new HandlerConnection();
        public static HandlerConnection BarcodeConn = new HandlerConnection();
        public static int I2CFailcnt = 0;
        public static int I2CFailToDisonnectCount = 0;
        public static string SaveLogData = string.Empty;
        public static bool isFinishedAddchart = false;
       
        public enum STATE
        {
            Manage,
            Main,
            Vision,
            Motion,
        }

        private static int state = 0;
        public static int State
        {
            get { return state; }
            set { if (state != value) state = value; StateChange?.Invoke(null, EventArgs.Empty); }
        }

        public static event EventHandler StateChange = null;

        public static string BaseDir = "C:\\6AxisTester\\";
        public static string RecipeDir = BaseDir + "Recipe\\";
        public static string ViewRecipeDir = BaseDir + "RecipeViewer\\";
        public static string SpecDir = BaseDir + "Spec\\";
        public static string RootDir = BaseDir + "\\DoNotTouch\\";
        public static string DataDir = BaseDir + "\\Data\\";
        public static string AFPIDDir = BaseDir + "FW\\AFPID\\";
        public static string OISXPIDDir = BaseDir + "FW\\OISXPIDDir\\";
        public static string OISYPIDDir = BaseDir + "FW\\OISYPIDDir\\";
        public static string OISFWDir = BaseDir + "FW\\OISFW\\";
        public static string OISBaseCalDir = BaseDir + "FW\\OISBaseCal\\";
        public static string PackageDir = BaseDir + "Package\\";
        public static string OptionPath = RootDir + "OptionState.txt";
        public static string YieldPath = RootDir + "Yield.txt";
        public static string YieldItemPath = RootDir + "YieldItem.txt";
        public static string CurrentPath = RootDir + "CurrPath.txt";
        public static string TestTimeDir = RootDir + "TestTime.txt";
        public static string VisionFileDir = RootDir + "VisionFile.txt";
        public static string RetryCountDir = RootDir + "RetryCount.txt";
        public static string PasswordDir = RootDir + "PW.txt";
        public static string MotionDir = RootDir + "MotionData.mot";
        public static string LogResultDir = BaseDir + "Result\\";
        public static string LogErrorImageDir = LogResultDir + "Log\\";

        public static DateTime LogDate = new DateTime();
        public static string FailNumber = string.Empty;
        public static string ActID = string.Empty;
        public static byte[] ActID_Memory = new byte[8];
        public static string PosturePos = string.Empty;
        public static bool BarcodeConState = false;
        public static bool TCPCOnState = false;
        public static bool IsPostureS_End = true;

        public static string PKGRelease(string srcdir, string Ext, string destdir)
        {

            string[] Arr = Directory.GetFiles(srcdir, Ext);
            string destFile = string.Empty;
            for (int i = 0; i < Arr.Length; i++)
            {
                if (Arr[i].Contains("CurrPath") || Arr[i].Contains("Yield") || Arr[i].Contains("YieldItem") || Arr[i].Contains("TestTime"))
                    continue;
                destFile = destdir + Arr[i].Substring(srcdir.Length);
                if (File.Exists(destFile))
                    File.Delete(destFile);
                File.Move(Arr[i], destFile);
              
            }
            return destFile;
        }
        public static void SetTextLine(string path, List<string> list)
        {
            try
            {
                string FilePath = path;
                //if (!File.Exists(FilePath)) return;
                StreamWriter sw = new StreamWriter(FilePath);
                for (int i = 0; i < list.Count; i++)
                { sw.WriteLine(list[i]); }
                sw.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }
        public static List<string> GetTextAll(string path)
        {
            List<string> result = new List<string>();
            string FilePath = path;
            if (!File.Exists(FilePath)) return null;
            StreamReader sr = new StreamReader(FilePath);
            while (sr.Peek() >= 0)
            {
                result.Add(sr.ReadLine());
            }
            sr.Close();
            return result;
        }
        public static byte[] BinFileRead(string fileName)
        {
            byte[] reselt;
            if (fileName != "")
            {
                if (!File.Exists(fileName))
                {
                    return null;
                }
                BinaryReader binReader = new BinaryReader(File.Open(fileName, FileMode.Open));
                int count = (int)binReader.BaseStream.Length;
                reselt = binReader.ReadBytes(count);
                binReader.Close();
            }
            else
            {
                return null;
            }
            return reselt;
        }
        public static string OpenFile(string InitDir, string ext, bool save = false)
        {
            FileDialog op;
            if (save) op = new SaveFileDialog();
            else op = new OpenFileDialog();

            op.InitialDirectory = InitDir;
            if (ext != "") ext = ext.Remove(0, 1);
            op.Filter = "*." + ext + "|*." + ext;
            if (op.ShowDialog() == DialogResult.OK)
                return op.FileName;
            else return null;
        }
        public static string CreateDateDir()
        {
            DateTime dt = STATIC.LogDate;
            string dir = string.Format("{0}\\{1}\\{2}\\{3}\\", DataDir, dt.Year, dt.Month, dt.Day);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            return dir;
        }
        public static char GetEthernetIPv4()
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                // Wi-Fi 제외 조건
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                    continue;

                // 비활성화된 NIC 제외
                if (ni.OperationalStatus != OperationalStatus.Up)
                    continue;

                // IPv4 검색
                foreach (UnicastIPAddressInformation ip in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                    {

                        string s = ip.Address.ToString();

                        return s[s.Length - 1];
                    }
                }
            }
            return '0';
        }

        public static NamedPipeClient clientPipe = null;
        public static Recipe Rcp = new Recipe();
        public static Process Process = new Process();
        public static DLN Dln = new DLN();
        //public static DrvIC DrvIC = new DrvIC();

        public static I2CControl dln_control = new I2CControl(Dln.DLNi2c[3], LogHelper.LogWrite);
        public static AK7326_Ext DrvIC = new AK7326_Ext(Process.AddLog, dln_control);

        public static DW9836N DW9836 = new DW9836N(dln_control);
        public static MCUH503 MCUH503 = new H503_AKM(DrvIC, dln_control);
        //public static MCUH503 MCUH503 = new H503_DW(DW9836, dln_control);

        public static F_Manual fManual = null; //new F_Manual(MCUH503.OIS, DrvIC,Process.AddLog, MCUH503);
        public static F_Manaul_Register fManual_Register = null;//new F_Manaul_Register(MCUH503.OIS, DrvIC, dln_control, Process.AddLog, Process.Dln.PowerOnOff , MCUH503);
        public static BootLoadinit AppLazyinit = new BootLoadinit();

        //Load 후 변경하기 위해 추가한 로직
        public static void Lazyinit(bool useAKM)
        {
            if (useAKM)
            {
                MCUH503 = new H503_AKM(DrvIC, dln_control);
                //fManual = new F_Manual(MCUH503.OIS, DrvIC, Process.AddLog, MCUH503);
                //fManual_Register = new F_Manaul_Register(MCUH503.OIS, DrvIC, dln_control, Process.AddLog, Process.Dln.PowerOnOff, MCUH503);
            }
            else
            {
                MCUH503 = new H503_DW(DW9836, dln_control);
                //fManual = new F_Manual(MCUH503.OIS, DrvIC, Process.AddLog, MCUH503);
                //fManual_Register = new F_Manaul_Register(MCUH503.OIS, DrvIC, dln_control, Process.AddLog, Process.Dln.PowerOnOff, MCUH503);
            }
            fManual = new F_Manual(MCUH503.OIS, DrvIC, Process.AddLog, MCUH503);
            fManual_Register = new F_Manaul_Register(MCUH503.OIS, DrvIC, dln_control, Process.AddLog, Process.Dln.PowerOnOff, MCUH503);

            //clientPipe = new NamedPipeClient("MyTestProgram");
        }
    }
    public static class DataIO
    {
        public static string SerializeToXML<T>(this T toSerialize)
        {
            try
            {
                XmlSerializer xmlSerializer = new XmlSerializer(typeof(T));
                XmlSerializerNamespaces ns = new XmlSerializerNamespaces();
                using (var ms = new MemoryStream())
                {
                    using (var xw = XmlWriter.Create(ms, new XmlWriterSettings()
                    {
                        Encoding = new UTF8Encoding(false),
                        Indent = true,
                    }))
                    {
                        xmlSerializer.Serialize(xw, toSerialize, ns);
                        return Encoding.UTF8.GetString(ms.ToArray());
                    }
                }
            }
            catch
            { return string.Empty; }

        }
        public static bool SerializeToXMLFile<T>(this T toSerialize, string FileName) where T : class, new()
        {
            try
            {
                string dir = Path.GetDirectoryName(FileName);
                try { Directory.CreateDirectory(dir); }
                catch
                { return false; }
                string backFile = Path.ChangeExtension(FileName, ".bak");
                if (File.Exists(backFile))
                    File.Delete(backFile);
                try { File.WriteAllText(backFile, toSerialize.SerializeToXML<T>()); }
                //try { File.WriteAllText(backFile, toSerialize.SerializeToXMLWithCategory<T>()); }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.ToString());
                    return false;
                }
                FileInfo info = new FileInfo(backFile);
                if (info.Length == 0)
                { return false; }

                if (File.Exists(FileName))
                    File.Delete(FileName);
                File.Move(backFile, FileName);
                return true;
            }
            catch { return false; }
        }
        
        
        public static object Deserialize<T>(this string toDeserialize) where T : class, new()
        {
            try
            {
                XmlSerializer xmlSerializer = new XmlSerializer(typeof(T));
                using (StringReader txtReader = new StringReader(toDeserialize))
                {
                    return xmlSerializer.Deserialize(txtReader);
                }
            }
            catch
            { return default(T); }
        }
        public static T DeserializeXMLFileToObject<T>(string FileName) where T : class, new()
        {
            try
            {
                string xml = File.ReadAllText(FileName);
                return xml.Deserialize<T>() as T;
            }
            catch
            {
                return default(T);
            }
        }

        public static T GetEnumArttribute<T>(Enum val) where T : Attribute
        {
            Type enumT = val.GetType();
            string enumName = Enum.GetName(enumT, val);
            if (enumName != null)
            {
                FieldInfo finfo = enumT.GetField(enumName);
                if (finfo != null)
                {
                    T attri = (T)Attribute.GetCustomAttribute(finfo, typeof(T));
                    return attri;
                }
            }

            return null;
        }
        public static T GetCustomAttribute<T>(PropertyDescriptor p) where T : Attribute
        {
            T attri = (T)p.Attributes[typeof(T)];
            return attri;

        }
    }
}