using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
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
    public ObservableCollection<TodoItem> Todos { get; } = new();
    public List<EPlanType> PlanTypes { get; set; } = new();
    private EPlanType _selectedPlanType = EPlanType.day;

    public EPlanType SelectedPlanType
    {
        get => _selectedPlanType;
        set { SetProperty(ref _selectedPlanType, value); }
    }

    public ICommand AddCommand { get; }
    public ICommand DeleteCommand { get; }

    public UserViewModel()
    {
        PlanTypes.Add(EPlanType.day);
        PlanTypes.Add(EPlanType.month);
        PlanTypes.Add(EPlanType.week);
        PlanTypes.Add(EPlanType.year);
        AddCommand = new RelayCommand(AddTodo, () => !string.IsNullOrWhiteSpace(NewTodoText));
        DeleteCommand = new RelayCommand(p =>
        {
            if (p is TodoItem item) Todos.Remove(item);
            SaveToFile();
        });
        Todos.CollectionChanged += OnTodosChanged;
        LoadDataFromFile();
    }

    private void AddTodo()
    {
        string title = NewTodoText.Trim();
        Todos.Add(new TodoItem { Title = title, PlanType = SelectedPlanType, StartTime = DateTime.UtcNow.ToString("yyyy-MM-dd") });
        NewTodoText = "";
        SaveToFile();
    }

    public string NewTodoText
    {
        get => _newTodoText;
        set
        {
            SetProperty(ref _newTodoText, value);
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string StatusText => $"共{Todos.Count} 项,已完成 {Todos.Count(t => t.Done)} 项";

    // 订阅/退订每个条目的 PropertyChanged，并在列表增删时通知 StatusText
    private void OnTodosChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
            foreach (TodoItem item in e.NewItems)
                item.PropertyChanged += OnTodoPropertyChanged;

        if (e.OldItems is not null)
            foreach (TodoItem item in e.OldItems)
                item.PropertyChanged -= OnTodoPropertyChanged;

        OnPropertyChanged(nameof(StatusText));
        SaveToFile();
    }

    private void OnTodoPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TodoItem.Done))
        {
            OnPropertyChanged(nameof(StatusText));
            SaveToFile();
        }
    }

    private async void SaveToFile()
    {
        string path = "./data.txt";


        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (!File.Exists(path))
        {
            using FileStream fs = File.Create(path);
            fs.Close();
        }

        if (File.Exists(path))
        {
            string str = JsonSerializer.Serialize(Todos);
            await File.WriteAllTextAsync(path, str, Encoding.UTF8);
        }
    }

    private void LoadDataFromFile()
    {
        string path = "./data.txt";
        if (!File.Exists(path))
        {
            using FileStream fs = File.Create(path);
            fs.Close();
        }

        string content = File.ReadAllText("./data.txt", Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(content)) return;
        ObservableCollection<TodoItem>? List = JsonSerializer.Deserialize<ObservableCollection<TodoItem>>(content);
        if (List is null) return;
        foreach (var item in List)
        {
            Todos.Add(item);
        }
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
        set
        {
            if (value.Equals(true))
            {
                DoneTime = DateTime.UtcNow.ToString("yyyy-MM-dd");
            }
            else
            {
                DoneTime = "";
            }

            SetProperty(ref _done, value);
        }
    }

    private EPlanType _planType;

    public EPlanType PlanType
    {
        get => _planType;
        set { SetProperty(ref _planType, value); }
    }

    private string _startTime = "";
    private string? _doneTime = "";

    public string StartTime
    {
        get => _startTime;
        set { SetProperty(ref _startTime, value); }
    }

    public string? DoneTime
    {
        get => _doneTime;
        set { SetProperty(ref _doneTime, value); }
    }
}