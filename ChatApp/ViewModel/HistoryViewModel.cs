using ChatApp.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace ChatApp.ViewModel
{
    public class HistoryViewModel : ViewModelBase
    {
        private ConversationStorage storage = new ConversationStorage();
        private List<Conversation> all = new();

        public ObservableCollection<Conversation> Conversations { get; } = new();
        public ObservableCollection<ChatLine> SelectedMessages { get; } = new();

        private string searchText = "";
        public string SearchText
        {
            get { return searchText; }
            set
            {
                searchText = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }

        private Conversation? selectedConversation;
        public Conversation? SelectedConversation
        {
            get { return selectedConversation; }
            set
            {
                selectedConversation = value;
                OnPropertyChanged();
                LoadSelected();
            }
        }

        public async Task LoadAsync()
        {
            try
            {
                all = await storage.GetConversations();
                ApplyFilter();
            }
            catch (StorageException ex)
            {
                MessageBox.Show(ex.Message);
            }
        }


        private void ApplyFilter()
        {
            var results = all
                .Where(c => c.OtherName.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(c => c.StartedAt);

            Conversations.Clear();
            foreach (Conversation c in results) Conversations.Add(c);
        }

        private async void LoadSelected()
        {
            SelectedMessages.Clear();
            Conversation? chosen = SelectedConversation;
            if (chosen is null) return;

            try
            {
                List<ChatLine> lines = await storage.FileLoader(chosen.Id);
                if (SelectedConversation?.Id != chosen.Id) return;   
                foreach (ChatLine line in lines) SelectedMessages.Add(line);
            }
            catch (StorageException ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}