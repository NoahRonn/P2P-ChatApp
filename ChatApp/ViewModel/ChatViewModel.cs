using ChatApp.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace ChatApp.ViewModel
{
    public class ChatViewModel : ViewModelBase
    {
        public ObservableCollection<ChatLine> Messages { get; } = new();
        public ChatConnector Session { get; set; }
        public string MyName;
        public string OtherName;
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
                    Text = OtherName + "disconnected."
                    Local = false
                });
            });
        }

        private void OnMessageRecieved(ProtocolMessage message) //Show the ProtocolMessage
        {
            if (message is null) return;

            string sender = string.IsNullOrWhiteSpace(message.Name) ? OtherName : message.Name;

            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                Messages.Add(new ChatLine{ChatName = message.Name, Text = message.Message ?? string.Empty, Local = false});
            });
        }

        private void Send()
        {
            Messages.Add(new ChatLine { ChatName = "Me", Text = TypedText, Local = true});
            TypedText = "";
        }
    }
}
