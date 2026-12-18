using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChatApp.Model
{
        public class ChatProtocolException : Exception
        {
            public ChatProtocolException() : base()
            {
            }

            public ChatProtocolException(string message) : base(message)
            {
            }

            public ChatProtocolException(string message, Exception innerException)
            : base(message, innerException)
            {
            }
        }
}
