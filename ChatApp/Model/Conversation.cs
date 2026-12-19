using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ChatApp.Model
{
    public class Conversation
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string OtherName { get; set; } = "";
        public DateTime StartedAt { get; set; } = DateTime.Now;

        [JsonIgnore]
        public List<ChatLine> Messages { get; set; } = new();
    }
}