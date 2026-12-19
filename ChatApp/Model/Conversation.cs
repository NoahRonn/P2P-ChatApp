using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChatApp.Model
{
    public class Conversation
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string OtherName { get; set; } = "";
        public DateTime StartedAt { get; set; } = DateTime.Now;
        public List<ChatLine> Messages { get; set; } = new();
    }
}
