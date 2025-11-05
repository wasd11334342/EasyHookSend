using EasyHook;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Ipc;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace EasyhookSend
{
    public partial class Form1 : Form
    {
        private SocketHookController _controller;
        private int _currentSocket = -1;

        public Form1()
        {
            InitializeComponent();
            _controller = new SocketHookController(this);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(textBox1.Text, out int processId))
            {
                MessageBox.Show("請輸入有效的進程 ID", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                if (_controller.InjectProcess(processId))
                {
                    button1.Enabled = false;
                    button2.Enabled = true;
                    btnSendPacket.Enabled = true;
                    textBox1.Enabled = false;
                    MessageBox.Show($"成功注入進程 {processId}", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("注入失敗，請檢查 PID 或權限", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"注入錯誤: {ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                _controller.CancelInjection();
                button1.Enabled = true;
                button2.Enabled = false;
                btnSendPacket.Enabled = false;
                textBox1.Enabled = true;
                textBox1.Text = "Enter PID";
                label1.Text = "";
                listBoxReceivedPackets.Items.Clear();
                _currentSocket = -1;
                MessageBox.Show("已取消注入，鉤子已移除，目標進程未關閉", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"取消注入錯誤: {ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSendPacket_Click(object sender, EventArgs e)
        {
            if (_currentSocket == -1)
            {
                MessageBox.Show("無有效的套接字 ID，請先注入並捕獲套接字", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string packetData = textBoxPacket.Text.Trim();
            if (string.IsNullOrEmpty(packetData))
            {
                MessageBox.Show("請輸入封包資料", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                byte[] packetBytes;
                if (Regex.IsMatch(packetData, @"^[0-9A-Fa-f]+$"))
                {
                    packetBytes = HexStringToByteArray(packetData);
                }
                else
                {
                    packetBytes = System.Text.Encoding.ASCII.GetBytes(packetData);
                }

                if (_controller.SendPacket(_currentSocket, packetBytes))
                {
                    MessageBox.Show($"成功發送封包到套接字 {_currentSocket}", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("發送封包失敗", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"發送封包錯誤: {ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private byte[] HexStringToByteArray(string hex)
        {
            if (hex.Length % 2 != 0)
                throw new ArgumentException("十六進位字串長度必須為偶數");

            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < hex.Length; i += 2)
            {
                bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
            }
            return bytes;
        }

        public void AddSocketToLabel(int socket)
        {
            Invoke(new Action(() =>
            {
                _currentSocket = socket;
                label1.Text = socket.ToString();
            }));
        }

        public void DisplayReceivedPacket(int socket, byte[] data)
        {
            Invoke(new Action(() =>
            {
                string hexData = BitConverter.ToString(data).Replace("-", " ");
                listBoxReceivedPackets.Items.Add($"Socket {socket}: {hexData}");
            }));
        }

        public void ReportException(Exception ex)
        {
            Invoke(new Action(() =>
            {
                MessageBox.Show($"鉤子異常: {ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }));
        }

        private void textBox1_TextChanged(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
    }

    public class SocketHookInjection : MarshalByRefObject, IEntryPoint
    {
        private SocketHookInterface _interface;
        private LocalHook _sendHook;
        private LocalHook _recvHook;
        private volatile bool _isRunning = true;
        private string _channelName;
        private string _injectionChannelName;
        private IpcServerChannel _injectionServerChannel;

        public SocketHookInjection(RemoteHooking.IContext context, string channelName, string injectionChannelName)
        {
            try
            {
                _channelName = channelName;
                _injectionChannelName = injectionChannelName;
                _interface = RemoteHooking.IpcConnectClient<SocketHookInterface>(channelName);
                _injectionServerChannel = RemoteHooking.IpcCreateServer<SocketHookInjection>(
                    ref _injectionChannelName,
                    System.Runtime.Remoting.WellKnownObjectMode.Singleton,
                    this,
                    WellKnownSidType.WorldSid);
            }
            catch (Exception ex)
            {
                throw new Exception($"IPC 連線失敗: {ex.Message}", ex);
            }
        }

        public void Run(RemoteHooking.IContext context, string channelName, string injectionChannelName)
        {
            try
            {
                // 確保每次注入重置鉤子
                _sendHook = null;
                _recvHook = null;

                _sendHook = LocalHook.Create(
                    LocalHook.GetProcAddress("ws2_32.dll", "send"),
                    new SendDelegate(SendHook),
                    this);

                _recvHook = LocalHook.Create(
                    LocalHook.GetProcAddress("ws2_32.dll", "recv"),
                    new RecvDelegate(RecvHook),
                    this);

                _sendHook.ThreadACL.SetExclusiveACL(new int[] { 0 });
                _recvHook.ThreadACL.SetExclusiveACL(new int[] { 0 });

                RemoteHooking.WakeUpProcess();

                while (_isRunning)
                {
                    Thread.Sleep(500);
                    try
                    {
                        _interface.Ping();
                    }
                    catch
                    {
                        _isRunning = false;
                    }
                }
            }
            catch (Exception ex)
            {
                _interface?.ReportException(ex);
            }
            finally
            {
                // 清理鉤子
                if (_sendHook != null)
                {
                    _sendHook.Dispose();
                    _sendHook = null;
                }
                if (_recvHook != null)
                {
                    _recvHook.Dispose();
                    _recvHook = null;
                }

                // 清理注入進程的 IPC 伺服器
                if (_injectionServerChannel != null)
                {
                    try
                    {
                        ChannelServices.UnregisterChannel(_injectionServerChannel);
                    }
                    catch { }
                    _injectionServerChannel = null;
                }
            }
        }

        #region 鉤子委託定義
        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi, SetLastError = true)]
        delegate int SendDelegate(IntPtr socket, IntPtr buffer, int length, int flags);

        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi, SetLastError = true)]
        delegate int RecvDelegate(IntPtr socket, IntPtr buffer, int length, int flags);
        #endregion

        #region 鉤子函數實現
        int SendHook(IntPtr socket, IntPtr buffer, int length, int flags)
        {
            try
            {
                if (_isRunning)
                {
                    int socketHandle = socket.ToInt32();
                    _interface.OnSocketDetected(socketHandle);
                }
                return send(socket, buffer, length, flags);
            }
            catch (Exception ex)
            {
                _interface?.ReportException(ex);
                return send(socket, buffer, length, flags);
            }
        }

        int RecvHook(IntPtr socket, IntPtr buffer, int length, int flags)
        {
            try
            {
                int result = recv(socket, buffer, length, flags);
                if (result > 0 && _isRunning)
                {
                    int socketHandle = socket.ToInt32();
                    byte[] data = new byte[result];
                    Marshal.Copy(buffer, data, 0, result);
                    _interface.OnPacketReceived(socketHandle, data);
                    _interface.OnSocketDetected(socketHandle);
                }
                return result;
            }
            catch (Exception ex)
            {
                _interface?.ReportException(ex);
                return recv(socket, buffer, length, flags);
            }
        }
        #endregion

        #region WinSock API 聲明
        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern int send(IntPtr s, IntPtr buf, int len, int flags);

        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern int recv(IntPtr s, IntPtr buf, int len, int flags);
        #endregion

        public bool SendPacket(IntPtr socket, byte[] packet)
        {
            try
            {
                if (packet == null || packet.Length == 0)
                    return false;

                IntPtr buffer = Marshal.AllocHGlobal(packet.Length);
                try
                {
                    Marshal.Copy(packet, 0, buffer, packet.Length);
                    int bytesSent = send(socket, buffer, packet.Length, 0);
                    return bytesSent > 0;
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
            catch (Exception ex)
            {
                _interface?.ReportException(ex);
                return false;
            }
        }

        public void StopInjection()
        {
            _isRunning = false;
        }
    }

    public abstract class SocketHookInterface : MarshalByRefObject
    {
        public abstract void OnSocketDetected(int socket);
        public abstract void OnPacketReceived(int socket, byte[] data);
        public abstract void ReportException(Exception ex);
        public abstract void Ping();
        public abstract bool SendPacket(int socket, byte[] packet);
        public abstract void StopInjection();
    }

    public class SocketHookController : SocketHookInterface
    {
        private Form1 _form;
        private HashSet<int> _sockets = new HashSet<int>();
        private string _channelName;
        private string _injectionChannelName;
        private IpcServerChannel _mainServerChannel;
        private int _injectedProcessId = -1;

        public SocketHookController(Form1 form)
        {
            _form = form;
        }

        public bool InjectProcess(int processId)
        {
            try
            {
                if (_injectedProcessId != -1)
                {
                    _form.ReportException(new Exception("已有注入進程，請先取消注入"));
                    return false;
                }

                if (!IsProcessRunning(processId))
                {
                    _form.ReportException(new Exception("目標進程不存在或已終止"));
                    return false;
                }

                // 清理舊狀態
                Cleanup();

                // 使用新的通道名稱
                _channelName = Guid.NewGuid().ToString();
                _injectionChannelName = Guid.NewGuid().ToString();

                _mainServerChannel = RemoteHooking.IpcCreateServer<SocketHookInterface>(
                    ref _channelName,
                    System.Runtime.Remoting.WellKnownObjectMode.Singleton,
                    this,
                    WellKnownSidType.WorldSid);

                RemoteHooking.Inject(
                    processId,
                    InjectionOptions.DoNotRequireStrongName,
                    System.Reflection.Assembly.GetExecutingAssembly().Location,
                    System.Reflection.Assembly.GetExecutingAssembly().Location,
                    _channelName, _injectionChannelName);

                _injectedProcessId = processId;
                Console.WriteLine($"Process {processId} successfully injected.");
                return true;
            }
            catch (Exception ex)
            {
                _form.ReportException(new Exception($"注入失敗: {ex.Message}", ex));
                Cleanup();
                return false;
            }
        }

        public void CancelInjection()
        {
            try
            {
                if (_injectedProcessId == -1)
                {
                    Console.WriteLine("No process is currently injected.");
                    _form.Invoke(new Action(() =>
                    {
                        MessageBox.Show("無注入進程，無需取消", "資訊", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }));
                    return;
                }

                Console.WriteLine($"Canceling injection for process {_injectedProcessId}...");
                try
                {
                    var injection = RemoteHooking.IpcConnectClient<SocketHookInjection>(_injectionChannelName);
                    injection.StopInjection();
                    Console.WriteLine("Injection stopped in the target process.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to connect to injected process: {ex.Message}");
                    _form.ReportException(new Exception($"無法連線至注入進程: {ex.Message}", ex));
                }

                Cleanup();
                Console.WriteLine("Injection cleanup completed successfully.");
                _form.Invoke(new Action(() =>
                {
                    MessageBox.Show($"已成功取消進程 {_injectedProcessId} 的注入並完成清理", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Cancel injection failed: {ex.Message}");
                _form.ReportException(new Exception($"取消注入失敗: {ex.Message}", ex));
            }
        }

        private void Cleanup()
        {
            Console.WriteLine("Cleaning up injection resources...");
            _sockets.Clear();
            _injectedProcessId = -1;

            if (_mainServerChannel != null)
            {
                try
                {
                    ChannelServices.UnregisterChannel(_mainServerChannel);
                    Console.WriteLine("Main server channel unregistered.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to unregister main server channel: {ex.Message}");
                }
                _mainServerChannel = null;
            }

            _channelName = null;
            _injectionChannelName = null;
            Console.WriteLine("Cleanup completed.");
        }

        public override void OnSocketDetected(int socket)
        {
            if (_sockets.Add(socket))
            {
                Console.WriteLine($"Socket detected: {socket}");
                _form.AddSocketToLabel(socket);
            }
        }

        public override void OnPacketReceived(int socket, byte[] data)
        {
            Console.WriteLine($"Packet received on socket {socket}: {BitConverter.ToString(data).Replace("-", " ")}");
            _form.DisplayReceivedPacket(socket, data);
        }

        public override bool SendPacket(int socket, byte[] packet)
        {
            try
            {
                var injection = RemoteHooking.IpcConnectClient<SocketHookInjection>(_injectionChannelName);
                Console.WriteLine($"Sending packet to socket {socket}: {BitConverter.ToString(packet).Replace("-", " ")}");
                return injection.SendPacket(new IntPtr(socket), packet);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send packet: {ex.Message}");
                _form.ReportException(new Exception($"發送封包失敗: {ex.Message}", ex));
                return false;
            }
        }

        public override void ReportException(Exception ex)
        {
            Console.WriteLine($"Exception reported: {ex.Message}");
            _form.ReportException(ex);
        }

        public override void Ping()
        {
        }

        public override void StopInjection()
        {
        }

        private bool IsProcessRunning(int processId)
        {
            try
            {
                Process.GetProcessById(processId);
                Console.WriteLine($"Process {processId} is running.");
                return true;
            }
            catch
            {
                Console.WriteLine($"Process {processId} is not running.");
                return false;
            }
        }
    }
}