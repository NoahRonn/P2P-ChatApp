using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Linq;
using System.Diagnostics;
using static ChatApp.Model.ProtocolMessage;
using ChatApp.Model;
using ChatApp.ViewModel;
using ChatApp.View;




namespace ChatApp
{

   

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    /// Use {socketname].Connect to reach out
    public partial class MainWindow : Window
    {
        public MainWindow()
        {

            InitializeComponent();
            MainViewModel mvm = new MainViewModel();
            mvm.ChatStarted += async chatVm =>
            {

                var chatWindow = new ChatWindow { DataContext = chatVm };
                chatWindow.Show();
            };
            mvm.HistoryRequested += hvm => new HistoryWindow { DataContext = hvm }.Show();
            DataContext = mvm;
        }

        
    }
}

