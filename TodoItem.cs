using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace Test1;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    public bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}

public sealed class UserViewModel : ObservableObject
{
    private string _newTodoText = "";

    public ICommand AddCommand { get; }
    public ICommand DeleteCommand { get; }

    public UserViewModel()
    {
        AddCommand = new RelayCommand(addTodo, () => !string.IsNullOrWhiteSpace(NewTodoText));
        DeleteCommand = new RelayCommand(p =>
        {
            if (p is TodoItem item) Todos.Remove(item);
        });
    }

    public string NewTodoText
    {
        get => _newTodoText;
        set { SetProperty(ref _newTodoText, value); }
    }
}

public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Predicate<object?>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null) : this(_ => execute(), canExecute is null ? null : _ => canExecute())
    {
    }

    public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    bool ICommand.CanExecute(object? parameter)
    {
        return _canExecute?.Invoke(parameter) ?? true;
    }

    void ICommand.Execute(object? parameter)
    {
        _execute(parameter);
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    //代码中改了状态导致CanExecute变化时,主动触发一次重新询问
    public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
}

public enum EPlanType
{
    day,
    week,
    month,
    year
}

public sealed class TodoItem : ObservableObject
{
    private string _title = "";

    public string Title
    {
        get => _title;
        set { SetProperty(ref _title, value); }
    }

    private bool _done;

    public bool Done
    {
        get => _done;
        set { SetProperty(ref _done, value); }
    }

    private EPlanType _planType;

    public EPlanType PlanType
    {
        get => _planType;
        set { SetProperty(ref _planType, value); }
    }
}