using System;
using System.Text.Json.Serialization;

namespace ChatApp.Model
{
        public class ProtocolMessage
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
}