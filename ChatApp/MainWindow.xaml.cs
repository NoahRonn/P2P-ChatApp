using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Linq;
using static ChatApp.ProtocolMessage;





namespace ChatApp
{


    class ProtocolMessage
    {
        public enum MessageType
        {
            NA,
            Message,
            RequestConnect,
            Denied,
            Approved,
            UserExit,
            Buzz
        }

        public MessageType Messagetype { get; set; }
        public DateTime Date { get; set; } = DateTime.Now;
        public string? Message { get; set; } = string.Empty;
        public string? Name { get; set; }


        public ProtocolMessage(MessageType Messagetype, DateTime Date, String? Message, String? Name)
        {
            this.Messagetype = Messagetype;
            this.Date = Date;
            this.Message = Message;
            this.Name = Name;
        }
    }

    class ChatConnection
    {
        public ChatConnection(Socket socket) {
            this.socket = socket;
            stream = new NetworkStream(socket);
            sw = new StreamWriter(stream) { AutoFlush = true };
            sr = new StreamReader(stream);

        }
        private Socket socket;
        private NetworkStream stream;
        private StreamReader sr;
        private StreamWriter sw;
        private String? otherName;

        public event Action<ProtocolMessage>? MessageReceived;
        public event Action? Disconnected;

        public async Task SendAsync(ProtocolMessage message)
        {
            string json = JsonSerializer.Serialize<ProtocolMessage>(message);
            await sw.WriteLineAsync(json);
        }
        public async Task ReceiveAsync()
        {
            try
            {
                while (true)
                {
                    string? line = await sr.ReadLineAsync();
                    if(line == null)
                    {
                        break;
                    }
                    var message = JsonSerializer.Deserialize<ProtocolMessage>(line);
                    if(message != null)
                    {
                        MessageReceived?.Invoke(message);
                    }
                    
                }
            }
            catch (IOException)
            {
                //Connection broke
            }
            finally
            {
                Close();
                Disconnected?.Invoke();
            }
        }
        public void Close()
        {
            sw.Close();
            sr.Close();
            socket?.Dispose();
            stream.Close();
        }
    }

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    /// Use {socketname].Connect to reach out
    public partial class MainWindow : Window
    {
        private Socket clientSocket;
        private Socket listenerSocket;

        private String SubmitIP;
        private int SubmitPort;

        private String localip;
        private String myName;

      

        public MainWindow()
        {

            InitializeComponent();
         
        }
        private async void InviteConnector(String targetIP, int targetPort)
        {

            try { 
            
                if (!IPAddress.TryParse(targetIP, out IPAddress? ip))
                {
                    MessageBox.Show("Invalid IP, check your spelling and resend");
                    return;
                }
               
                clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                ChatConnection CC = new ChatConnection(clientSocket);
                IPEndPoint userEndPoint = new IPEndPoint(ip, targetPort);

                await clientSocket.ConnectAsync(userEndPoint);

                

                //------------------------LEGACY-------------------------------------------------------------------

                if (UntangleMessage(line) is not ProtocolMessage Incoming)
                {
                    return;
                }



                if (Incoming.Messagetype == MessageType.Approved)
                {
                    MessageBox.Show("The other user " + Incoming.Name + " accepted!");
                }
                else if (Incoming.Messagetype == MessageType.Denied)
                {
                    MessageBox.Show("The other user " + Incoming.Name + " did not accept!");
                }
            }   //-----------------------------------------------------------------------------------------------
            catch (SocketException s)
            {
                MessageBox.Show("No user listening on that port");
            }
            }


        private async void ListenerConnector(int targetPort)
        {
            try
            {
                listenerSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                IPEndPoint localEndPoint = new IPEndPoint(IPAddress.Any, targetPort);
                listenerSocket.Bind(localEndPoint);
                listenerSocket.Listen(5);

                Socket connection = await listenerSocket.AcceptAsync();
                ChatConnection CC = new ChatConnection(connection);

                //------------------------------------------------------------------------

                if (UntangleMessage(line) is not ProtocolMessage ReadLine)
                {
                    return;
                }

                if (ReadLine.Messagetype == MessageType.RequestConnect)
                {

                    MessageBoxResult result = MessageBox.Show(ReadLine.Name + " wants to chat. Accept?", "Invitation", MessageBoxButton.YesNo);

                //-------------------LEGACY----------------------------------------------
                    if (result == MessageBoxResult.Yes)
                    {
                        await sw.WriteLineAsync(BuildMessage(MessageType.Approved));
                    }
                    else if (result == MessageBoxResult.No)
                    {
                        await sw.WriteLineAsync(BuildMessage(MessageType.Denied));
                            }
                }
                //-------------------------------------------------------------------------
            }

           
            catch (SocketException se)
            {
                MessageBox.Show("The port could not be opened, it may already be in use");
                return;
            }
        }

        private ProtocolMessage BuildMessage(MessageType type)
        {

            return new ProtocolMessage(type, DateTime.Now, null, myName);
        }

        private ProtocolMessage? UntangleMessage(String? line)
        {
            if (line is null)
            {
                MessageBox.Show("The other user disconnected");
                return null;
            }
            try
            {
                var ReadLine = JsonSerializer.Deserialize<ProtocolMessage>(line);
                return ReadLine;
            }
            catch (JsonException s)
            {
                MessageBox.Show("Invalid JSON object");
                return null;
            }
        }

        private void Send_Message()
        {

        }

        private void Save_Button_Click(object sender, RoutedEventArgs e)
        {

            SubmitIP = IPfield.Text;

            int.TryParse(Portfield_Submit.Text, out SubmitPort);
            myName = Name_Field.Text;
            InviteConnector(SubmitIP, SubmitPort);
            

        }

        private void Button_Listener(object sender, RoutedEventArgs e)
        {
            int.TryParse(Portfield_listen.Text, out SubmitPort);
            myName = Name_Field.Text;
            ListenerConnector(SubmitPort);
        }
    }
}

// --------------------------------------------------------------------------------------------------------------

