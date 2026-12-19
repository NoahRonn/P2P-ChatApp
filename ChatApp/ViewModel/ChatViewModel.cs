using ChatApp.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using static ChatApp.Model.ProtocolMessage;
//using static System.Net.Mime.MediaTypeNames;

namespace ChatApp.ViewModel
{
    public class ChatViewModel : ViewModelBase
    {
        public ObservableCollection<ChatLine> Messages { get; } = new();
        private ChatConnector Session { get; set; }
        private string MyName;
        private string OtherName;
        private string typedText = "";
        public string TypedText
        {
            get { return typedText; }
            set
            {
                typedText = value;
                OnPropertyChanged();     
            }
        }

        public ICommand SendCommand { get; }

        public ChatViewModel(ChatConnector connection, string myName, string otherName)
        {
            this.Session = connection;
            this.MyName = myName;
            this.OtherName = otherName;

            Session.MessageReceived += OnMessageRecieved;
            Session.Disconnected += OnDisconnect;


            SendCommand = new RelayCommand(_ => Send(), _ => !string.IsNullOrWhiteSpace(TypedText));
        }

        private void OnDisconnect()
        {
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                Messages.Add(new ChatLine
                {
                    ChatName = "System",
                    Text = OtherName + " disconnected.",
                    Local = false
                });
            });
        }

        private void OnMessageRecieved(ProtocolMessage message) //Show the ProtocolMessage
        {
            if (message is null) return;
            switch (message.Messagetype)
            {
                case MessageType.Message:
                    Messages.Add(new ChatLine { ChatName = OtherName, Text = message.Message ?? string.Empty, Local = false });
                    break;
                case MessageType.UserExit:
                    OnDisconnect();
                    break;
                case MessageType.Buzz:
                    //Buzz em
                    break;
            }
        }

        private async void Send()
        {
            string text = TypedText;
            Messages.Add(new ChatLine { ChatName = MyName, Text = text, Local = true});
            
            TypedText = "";
            try
            {
                await Session.SendAsync(new ProtocolMessage(MessageType.Message, DateTime.Now, text, MyName));
            }
            catch (IOException)
            {
                // add a system line: the message could not be sent
            }
        }

        public async Task LeaveAsync()
        {
            try
            {
                await Session.SendAsync(new ProtocolMessage(MessageType.UserExit, DateTime.Now, null, MyName));
            }
            catch (IOException ex)
            {
                Debug.WriteLine("The user already disconnected");
            }
            finally
            {
                Session.Close();
            }
        }
    }
}
