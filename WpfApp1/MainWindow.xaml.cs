using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace WpfApp
{
    public partial class MainWindow : Window
    {
       
        private int sharedData = 0;
        private readonly object _lock = new object();

       
        private readonly List<int> buffer = new List<int>();
        private bool running = false;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnRace_Click(object sender, RoutedEventArgs e)
        {
            sharedData = 0;
            TxtOutput.Text += "=== Гонка данных ===\n";

            Task t1 = Task.Run(() => RaceIncrement("Поток 1"));
            Task t2 = Task.Run(() => RaceIncrement("Поток 2"));
        }

        private void RaceIncrement(string name)
        {
            for (int i = 0; i < 1000; i++)
                sharedData++; 

            Dispatcher.Invoke(() =>
                TxtOutput.Text += $"{name} завершил. sharedData = {sharedData}\n");
        }

       
        private void BtnSafeAdd_Click(object sender, RoutedEventArgs e)
        {
            sharedData = 0;
            TxtOutput.Text += "\n=== Безопасное добавление (lock) ===\n";

            Task t1 = Task.Run(() => SafeIncrement("Поток 1"));
            Task t2 = Task.Run(() => SafeIncrement("Поток 2"));
        }

        private void SafeIncrement(string name)
        {
            for (int i = 0; i < 1000; i++)
            {
                lock (_lock)
                {
                    sharedData++;
                }
            }

            Dispatcher.Invoke(() =>
                TxtOutput.Text += $"{name} завершил. sharedData = {sharedData}\n");
        }

        private void BtnMonitorTimeout_Click(object sender, RoutedEventArgs e)
        {
            TxtOutput.Text += "\n=== Monitor с таймаутом ===\n";

            Task.Run(() =>
            {
                bool lockTaken = false;
                try
                {
                    lockTaken = Monitor.TryEnter(_lock, 1000);
                    if (lockTaken)
                    {
                        Dispatcher.Invoke(() => TxtOutput.Text += "Monitor захвачен!\n");
                        Thread.Sleep(2000); 
                    }
                    else
                    {
                        Dispatcher.Invoke(() => TxtOutput.Text += "Не удалось захватить Monitor (таймаут)\n");
                    }
                }
                finally
                {
                    if (lockTaken)
                        Monitor.Exit(_lock);
                }
            });
        }

        private void BtnStartProdCons_Click(object sender, RoutedEventArgs e)
        {
            if (running) return; 
            TxtOutput.Text += "\n=== Производитель-Потребитель ===\n";
            running = true;

            Task.Run(() => Producer());
            Task.Run(() => Consumer());
        }

        private void Producer()
        {
            int item = 1;
            while (running)
            {
                lock (_lock)
                {
                    buffer.Add(item);
                    Dispatcher.Invoke(() => TxtOutput.Text += $"Производитель добавил: {item}\n");
                    item++;
                    Monitor.Pulse(_lock);
                }
                Thread.Sleep(500); 
            }
        }

        private void Consumer()
        {
            while (running)
            {
                int? itemToProcess = null;
                lock (_lock)
                {
                    while (buffer.Count == 0)
                        Monitor.Wait(_lock); 

                    itemToProcess = buffer[0];
                    buffer.RemoveAt(0);
                }
                Dispatcher.Invoke(() => TxtOutput.Text += $"Потребитель обработал: {itemToProcess}\n");
                Thread.Sleep(1000); 
            }
        }

        
        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            TxtOutput.Clear();
        }
    }
}
