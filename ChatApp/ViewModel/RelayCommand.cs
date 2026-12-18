using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ChatApp.ViewModel
{
    public class RelayCommand : ICommand
    {
        private Action<object?> onClick;
        private Func<object?, bool>? Valid;

        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            onClick = execute ?? throw new ArgumentNullException(nameof(execute));
            Valid = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;

        }

        public bool CanExecute(object? parameter)
        {
            return Valid?.Invoke(parameter) ?? true;
        }

        public void Execute(object? parameter)
        {
            onClick?.Invoke(parameter);
        }
    }
    
}
