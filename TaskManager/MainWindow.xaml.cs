using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace TaskManagerClone
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<ProcessInfo> ProcessList;
        private DispatcherTimer timer;

        public MainWindow()
        {
            InitializeComponent();

            ProcessList = new ObservableCollection<ProcessInfo>();
            ProcessGrid.ItemsSource = ProcessList;

            
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += (s, e) => UpdateProcesses();
            timer.Start();

            
            UpdateProcesses();
        }

        
        public class ProcessInfo : INotifyPropertyChanged
        {
            private string _name;
            private int _id;
            private string _memory;
            private string _priority;
            private string _status;

            public string Name
            {
                get => _name;
                set { if (_name != value) { _name = value; OnPropertyChanged(nameof(Name)); } }
            }

            public int Id
            {
                get => _id;
                set { if (_id != value) { _id = value; OnPropertyChanged(nameof(Id)); } }
            }

            
            public string Memory
            {
                get => _memory;
                set { if (_memory != value) { _memory = value; OnPropertyChanged(nameof(Memory)); } }
            }

            
            public string Priority
            {
                get => _priority;
                set { if (_priority != value) { _priority = value; OnPropertyChanged(nameof(Priority)); } }
            }

            
            public string Status
            {
                get => _status;
                set { if (_status != value) { _status = value; OnPropertyChanged(nameof(Status)); } }
            }

            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnPropertyChanged(string propName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

        
        private void UpdateProcesses()
        {
            ProcessList.Clear();

            foreach (var p in Process.GetProcesses())
            {
                string name = p.ProcessName;
                string memory = "N/A";
                string priority = "N/A";
                string status = "N/A";

                try
                {
                    memory = (p.WorkingSet64 / 1024).ToString() + " KB";
                }
                catch { }

                try
                {
                    priority = p.PriorityClass.ToString();
                }
                catch { }

                try
                {
                    status = p.Responding ? "Работает" : "Не отвечает";
                }
                catch { }

                ProcessList.Add(new ProcessInfo
                {
                    Id = p.Id,
                    Name = name,
                    Memory = memory,
                    Priority = priority,
                    Status = status
                });
            }
        }
        
        private void KillProcess_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.CommandParameter is ProcessInfo info)
            {
                try
                {
                    var p = Process.GetProcessById(info.Id);
                    p.Kill();
                    info.Status = "Terminated";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось убить процесс: " + ex.Message);
                }
            }
        }

        private void SetHighPriority_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.CommandParameter is ProcessInfo info)
            {
                try
                {
                    var p = Process.GetProcessById(info.Id);
                    p.PriorityClass = ProcessPriorityClass.High;
                    info.Priority = p.PriorityClass.ToString();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось изменить приоритет: " + ex.Message);
                }
            }
        }

        private void SetNormalPriority_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.CommandParameter is ProcessInfo info)
            {
                try
                {
                    var p = Process.GetProcessById(info.Id);
                    p.PriorityClass = ProcessPriorityClass.Normal;
                    info.Priority = p.PriorityClass.ToString();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось изменить приоритет: " + ex.Message);
                }
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = SearchBox.Text.ToLower();
            
            if (string.IsNullOrWhiteSpace(query))
            {
                ProcessGrid.ItemsSource = ProcessList;
                return;
            }
            
            var filtered = ProcessList
                .Where(p => p.Name != null && p.Name.ToLower().Contains(query))
                .ToList();
            
            ProcessGrid.ItemsSource = filtered;
        }
        
        private void CpuAffinityMenu_Click(object sender, RoutedEventArgs e)
        {
            
            var menuItem = sender as MenuItem;
            var processInfo = menuItem?.CommandParameter as ProcessInfo;
            if (processInfo == null) return;

            try
            {
                
                var process = Process.GetProcessById(processInfo.Id);

                
                int coreCount = Environment.ProcessorCount;

                
                var contextMenu = new ContextMenu();

                
                long currentMask = (long)process.ProcessorAffinity;

                
                for (int i = 0; i < coreCount; i++)
                {
                    var mi = new MenuItem
                    {
                        Header = $"Ядро {i + 1}",
                        IsCheckable = true,
                        IsChecked = (currentMask & (1 << i)) != 0,
                        StaysOpenOnClick = true
                    };

                    
                    mi.Click += (s, args) =>
                    {
                        
                        long mask = 0;
                        foreach (MenuItem item in contextMenu.Items)
                        {
                            if (item.IsChecked)
                                mask |= 1 << contextMenu.Items.IndexOf(item);
                        }

                        
                        process.ProcessorAffinity = (IntPtr)mask;
                    };

                    contextMenu.Items.Add(mi);
                }

                
                contextMenu.IsOpen = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при установке ядер: " + ex.Message);
            }
        }



    }
}
