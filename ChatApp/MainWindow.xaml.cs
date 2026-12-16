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
using System.Diagnostics;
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

        [JsonConstructor]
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
       
        private Socket socket;
        private NetworkStream stream;
        private StreamReader sr;
        private StreamWriter sw;
        private String? otherName;

        public event Action<ProtocolMessage>? MessageReceived;
        public event Action? Disconnected;

        private bool isClosed;
        private bool closedByLocal;

        public ChatConnection(Socket socket)
        {
            this.socket = socket;
            stream = new NetworkStream(socket);
            sw = new StreamWriter(stream) { AutoFlush = true };
            sr = new StreamReader(stream);

        }


        public async Task SendAsync(ProtocolMessage message) //Needs an IOException catch if connection is dead
        {
            if (isClosed) return;
            try
            {
                string json = JsonSerializer.Serialize<ProtocolMessage>(message);
                await sw.WriteLineAsync(json);
            } 
            catch (IOException)
            {
                Close();
            }
            catch (ObjectDisposedException)
            {
                // Connection was closed while sending.
                Close();
            }
        }



        public async Task ReceiveAsync()
        {
            try
            {
                while (!isClosed)
                {
                    try
                    {
                        string? line = await sr.ReadLineAsync();
                        if (line == null)
                        {
                            break;
                        }
                        var message = JsonSerializer.Deserialize<ProtocolMessage>(line);
                        if (message != null)
                        {
                            MessageReceived?.Invoke(message);
                        }
                    }
                    catch (JsonException) //Invalid input does not kill the connection
                    {
                        Debug.WriteLine("A JSON Exception occurred, " + "\n" +
                                        "something is wrong with the text and the message could not be deserialized. " + 
                                        "\n" + "Skipping message");
                    }
                }
            }
            catch (IOException)
            {
                //Connection has dropped
                Debug.WriteLine("A network error occurred, reciever shutting down...");
            }
            catch (ObjectDisposedException)
            {
                isClosed = true; //Kills the receiver loop
                Debug.WriteLine("Close was called on the receiver, shutting down...");
            }
            finally
            { 
                Close();
            if (closedByLocal)
            {
                Disconnected?.Invoke();
            }

            }
        }
        public void Close()
        {
            if (isClosed) return;
            isClosed = true;
            closedByLocal = true;
            sr.Dispose();
            sw.Dispose();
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

            try
            {

                if (!IPAddress.TryParse(targetIP, out IPAddress? ip))
                {
                    MessageBox.Show("Invalid IP, check your spelling and resend");
                    return;
                }

                clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IPEndPoint userEndPoint = new IPEndPoint(ip, targetPort);
                await clientSocket.ConnectAsync(userEndPoint);

                ChatConnection cc = new ChatConnection(clientSocket); //Create connector class

                cc.MessageReceived += msg => HandleMessage(cc, msg);
                cc.Disconnected += () => { MessageBox.Show("The other user disconnected"); };

                _ = cc.ReceiveAsync();
                await cc.SendAsync(BuildMessage(MessageType.RequestConnect));
            }
            catch (SocketException)
            {
                MessageBox.Show("No user listening on that port");
            }
            catch (IOException)
            {
                MessageBox.Show("A network error occurred while connecting.");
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
                listenerSocket.Close();
                ChatConnection cc = new ChatConnection(connection);

                cc.MessageReceived += msg => HandleMessage(cc, msg);
                cc.Disconnected += () => { MessageBox.Show("The other user disconnected"); };
                _ = cc.ReceiveAsync();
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


        async void HandleMessage(ChatConnection cc, ProtocolMessage msg)
        {
            try
            {
                switch (msg.Messagetype)
                {
                    case MessageType.RequestConnect:
                        MessageBoxResult result = MessageBox.Show(msg.Name + " wants to chat. Accept?", "Invitation", MessageBoxButton.YesNo);
                        if (result == MessageBoxResult.Yes)
                        {
                            await cc.SendAsync(BuildMessage(MessageType.Approved));
                        }
                        else if (result == MessageBoxResult.No)
                        {
                            await cc.SendAsync(BuildMessage(MessageType.Denied));
                            cc.Close();
                        }
                        break;

                    case MessageType.Approved:
                        MessageBox.Show(msg.Name + " accepted");
                        break;

                    case MessageType.Denied:
                        MessageBox.Show(msg.Name + " did not accept");
                        cc.Close();
                        break;
                }
            }
            catch (IOException)
            {
                MessageBox.Show("The other user disconnected");
            }
        }
        /*  NA,
        Message,
        RequestConnect,
        Denied,
        Approved,
        UserExit,
        Buzz
        */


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

