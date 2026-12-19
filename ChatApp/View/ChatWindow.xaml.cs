using ChatApp.ViewModel;
using System;
using System.Media;
using System.Windows;


namespace ChatApp.View
{
    public partial class ChatWindow : Window
    {
        public ChatWindow()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                if (DataContext is ChatViewModel vm) vm.BuzzReceived += OnBuzz;
            };

            Closed += (s, e) => _ = (DataContext as ChatViewModel)?.LeaveSession();
        }

        private void OnBuzz()
        {
            SystemSounds.Exclamation.Play();
        }
    }
}