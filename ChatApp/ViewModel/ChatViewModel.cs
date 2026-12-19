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
using System.Windows.Shapes;
using static ChatApp.Model.ProtocolMessage;
//using static System.Net.Mime.MediaTypeNames;

namespace ChatApp.ViewModel
{
    public class ChatViewModel : ViewModelBase
    {
        public ObservableCollection<ChatLine> Messages { get; } = new();
        private ChatConnector Session { get; set; }
        private ConversationStorage storage = new ConversationStorage();
        private Conversation conversation;
        private string MyName;
        private string OtherName;
        private bool ConvoExist;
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
        private bool Disconnected;

        public ICommand SendCommand { get; }
        public ICommand BuzzCommand { get; }
        public event Action? BuzzReceived;


        public ChatViewModel(ChatConnector connection, string myName, string otherName)
        {
            this.Session = connection;
            this.MyName = myName;
            this.OtherName = otherName;
            this.conversation = new Conversation { OtherName = otherName, };

            Session.MessageReceived += OnMessageRecieved;
            Session.Disconnected += OnDisconnect;


            SendCommand = new RelayCommand(_ => Send(), _ => !string.IsNullOrWhiteSpace(TypedText));
            BuzzCommand = new RelayCommand(_ => SendBuzz(), _ => !Disconnected);
        }
        
        private void OnDisconnect()
        {
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                if (Disconnected) return;
                Disconnected = true;
                Messages.Add(new ChatLine{ChatName = "System",Text = OtherName + " disconnected.", Local = false});
            });
        }

        private async void SendBuzz()
        {

            try
            {
                await Session.SendAsync(new ProtocolMessage(MessageType.Buzz, DateTime.Now, null, MyName));
                Messages.Add(new ChatLine { ChatName = "System", Text = "You sent a buzz.", Local = true });
            }
            catch (IOException)
            {
                Messages.Add(new ChatLine { ChatName = "System", Text = "The buzz could not be sent.", Local = false });
            }
        }



        private void OnMessageRecieved(ProtocolMessage message) 
        {
            if (message is null) return;
            switch (message.Messagetype)
            {
                case MessageType.Message:
                    var line = (new ChatLine { ChatName = OtherName, Text = message.Message ?? string.Empty, Local = false });
                    Application.Current?.Dispatcher.BeginInvoke(async () => //Thread magic
                    {
                        Messages.Add(line);
                        SaveLine(line);
                    });
                    break;
                case MessageType.UserExit:
                    OnDisconnect();
                    break;
                case MessageType.Buzz:


                    Messages.Add(new ChatLine { ChatName = "System", Text = OtherName + " sent a buzz!", Local = false });
                    BuzzReceived?.Invoke();
                    break;
            }
        }

        private async void Send()
        {
            string text = TypedText;
            var line = (new ChatLine { ChatName = MyName, Text = text, Local = true});
            Messages.Add(line);
            
            TypedText = "";
            try
            {
                
                await Session.SendAsync(new ProtocolMessage(MessageType.Message, DateTime.Now, text, MyName));
            }
            catch (IOException)
            {
                Messages.Add(new ChatLine{ChatName = "System", Text = "Message could not be sent.", Local = false});
                return;
            }
            SaveLine(line);
        }

        private async void SaveLine(ChatLine line)
        {
            try
            {
                if (!ConvoExist)
                {
                    await storage.SaveConversation(conversation);
                    ConvoExist = true;
                }
                await storage.FileSaver(conversation.Id, line);
            }
            catch (StorageException)
            {
                Debug.WriteLine("Could not save message to conversation history");
                Messages.Add(new ChatLine { ChatName = "System", Text = "This message could not be saved to the history.", Local = false });
            }
        }

        public async Task LeaveSession()
        {
            try
            {

                await Session.SendAsync(new ProtocolMessage(MessageType.UserExit, DateTime.Now, null, MyName));
            }
            catch (IOException)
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
