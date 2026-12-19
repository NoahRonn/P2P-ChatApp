using ChatApp.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Xml.Linq;
using static ChatApp.Model.ProtocolMessage;

namespace ChatApp.ViewModel
{
    public class MainViewModel
    {
        public string UserName { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string PortNumber { get; set; } = string.Empty;

        public string ListenPort {  get; set; } = string.Empty;

        private Socket clientSocket;
        private Socket listenerSocket;

        private String localip;

        private HashSet<ChatConnector> activeChats = new();

        public ICommand ConnectCommand { get; }
        public ICommand ListenCommand { get; }

        public event Action<ChatViewModel>? ChatStarted;
        public ICommand HistoryCommand { get; }
        public event Action<HistoryViewModel>? HistoryRequested;

        public MainViewModel()
        {
            ConnectCommand = new RelayCommand(_ => StartConnect());
            ListenCommand = new RelayCommand(_ => StartListen());
            HistoryCommand = new RelayCommand(_ => HistoryRequested?.Invoke(new HistoryViewModel()));
        }

        private void StartConnect()
        {
            if (string.IsNullOrWhiteSpace(UserName))
            {
                MessageBox.Show("Enter a name first.");
                return;
            }
            if (!int.TryParse(PortNumber, out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("The port must be a number between 1 and 65535.");
                return;
            }
            InviteConnector(IpAddress, PortNumber);
        }

        private void StartListen()
        {
            if (string.IsNullOrWhiteSpace(UserName))
            {
                MessageBox.Show("Enter a name first.");
                return;
            }
            if (!int.TryParse(ListenPort, out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("The port must be a number between 1 and 65535.");
                return;
            }
            ListenerConnector(ListenPort);
        }


        private async void InviteConnector(String targetIP, string targetPort)
        {

            try
            {

                if (!IPAddress.TryParse(targetIP, out IPAddress? ip))
                {
                    MessageBox.Show("Invalid IP, check your spelling and resend");
                    return;
                }

                clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IPEndPoint userEndPoint = new IPEndPoint(ip, int.Parse(targetPort));
                await clientSocket.ConnectAsync(userEndPoint);

                ChatConnector cc = new ChatConnector(clientSocket);

                cc.MessageReceived += msg => HandleMessage(cc, msg);
                cc.Disconnected += () => { if (!activeChats.Contains(cc)) MessageBox.Show("The other user disconnected"); };

                _ = cc.Receiver();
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

        private async void ListenerConnector(string targetPort)
        {
            try
            {
                listenerSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                IPEndPoint localEndPoint = new IPEndPoint(IPAddress.Any, int.Parse(targetPort));
                listenerSocket.Bind(localEndPoint);
                listenerSocket.Listen(5);

                Socket connection = await listenerSocket.AcceptAsync();
                listenerSocket.Close();
                ChatConnector cc = new ChatConnector(connection);

                cc.MessageReceived += msg => HandleMessage(cc, msg);
                _ = cc.Receiver();
                cc.Disconnected += () => { if (!activeChats.Contains(cc)) MessageBox.Show("The other user disconnected"); };
            }

            catch (SocketException)
            {
                MessageBox.Show("The port could not be opened, it may already be in use");
                return;
            }
        }

        private ProtocolMessage BuildMessage(MessageType type)
        {

            return new ProtocolMessage(type, DateTime.Now, null, UserName);
        }


        async void HandleMessage(ChatConnector cc, ProtocolMessage msg)
        {
            if (activeChats.Contains(cc)) return;
            try
            {

                switch (msg.Messagetype)
                {
                    case MessageType.RequestConnect:
                        if (msg.Name is null) throw new ChatProtocolException();
                        MessageBoxResult ChatAsk = MessageBox.Show(msg.Name + " wants to chat. Accept?", "Invitation", MessageBoxButton.YesNo);
                        if (ChatAsk == MessageBoxResult.Yes)
                        {
                            await cc.SendAsync(BuildMessage(MessageType.Approved));
                            activeChats.Add(cc);
                            ChatStarted?.Invoke(new ChatViewModel(cc, UserName, msg.Name));
                        }
                        else if (ChatAsk == MessageBoxResult.No)
                        {
                            await cc.SendAsync(BuildMessage(MessageType.Denied));
                            cc.Close();
                        }
                        break;

                    case MessageType.Approved:
                        if (msg.Name is null) throw new ChatProtocolException();
                        MessageBox.Show(msg.Name + " accepted");
                        activeChats.Add(cc);
                        ChatStarted?.Invoke(new ChatViewModel(cc, UserName, msg.Name));
                        break;

                    case MessageType.Denied:
                        MessageBox.Show(msg.Name + " did not accept");
                        cc.Close();
                        break;
                }
            }
            catch (ChatProtocolException)
            {
                MessageBox.Show("There was an error with the other users name");
                if (!cc.IsClosed) // If an exception triggers, close it
                {
                    cc.Close();
                }
            }
            catch (IOException)
            {
                MessageBox.Show("Could not send send message");
                if (!cc.IsClosed) // If an exception triggers, close it
                {
                    cc.Close();
                }
            }
        }
    }
}
