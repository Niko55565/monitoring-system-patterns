using System;
using System.IO;
using System.Text.Json;

namespace MonitoringSystem
{

    public class MetricData
    {
        public string MetricName { get; }
        public double Value { get; }
        public double Threshold { get; }
        public DateTime Timestamp { get; }

        public MetricData(string metricName, double value, double threshold, DateTime timestamp)
        {
            MetricName = metricName ?? throw new ArgumentNullException(nameof(metricName));
            Value = value;
            Threshold = threshold;
            Timestamp = timestamp;
        }

        public override string ToString()
        {
            return $"Metric: {MetricName}, Value: {Value}, Threshold: {Threshold}, Time: {Timestamp:yyyy-MM-dd HH:mm:ss}";
        }
    }

    public class MetricEventArgs : EventArgs
    {
        public string EventType { get; }
        public MetricData Data { get; }

        public MetricEventArgs(string eventType, MetricData data)
        {
            EventType = eventType ?? throw new ArgumentNullException(nameof(eventType));
            Data = data ?? throw new ArgumentNullException(nameof(data));
        }
    }

 
    public delegate void MetricEventHandler(MetricEventArgs e);

    public class EventMonitor
    {
        public event MetricEventHandler? OnMetricExceeded;

        public void CheckMetric(string metricName, double value, double threshold)
        {
            Console.WriteLine($"[Monitor] Проверка: {metricName} = {value}, порог = {threshold}");

            if (value > threshold)
            {
                var eventData = new MetricData(
                    metricName: metricName,
                    value: value,
                    threshold: threshold,
                    timestamp: DateTime.Now
                );

                OnMetricExceeded?.Invoke(
                    new MetricEventArgs(
                        eventType: $"{metricName}_Exceeded",
                        data: eventData
                    )
                );
            }
        }
    }



    public interface IFormatStrategy
    {
        string Format(string eventType, MetricData data);
    }

    public class TextFormatStrategy : IFormatStrategy
    {
        public string Format(string eventType, MetricData data)
        {
            return $"[{data.Timestamp:yyyy-MM-dd HH:mm:ss}] " +
                   $"Событие: {eventType}; Метрика: {data.MetricName}; " +
                   $"Значение: {data.Value}; Порог: {data.Threshold}";
        }
    }

    public class JsonFormatStrategy : IFormatStrategy
    {
        public string Format(string eventType, MetricData data)
        {
            var payload = new
            {
                eventType,
                metric = data.MetricName,
                value = data.Value,
                threshold = data.Threshold,
                timestamp = data.Timestamp
            };

            return JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                WriteIndented = true
            });
        }
    }

    public class HtmlFormatStrategy : IFormatStrategy
    {
        public string Format(string eventType, MetricData data)
        {
            return $"""
                   <html>
                     <body>
                       <h2>Критическое событие мониторинга</h2>
                       <p><b>Тип события:</b> {eventType}</p>
                       <p><b>Метрика:</b> {data.MetricName}</p>
                       <p><b>Значение:</b> {data.Value}</p>
                       <p><b>Порог:</b> {data.Threshold}</p>
                       <p><b>Время:</b> {data.Timestamp:yyyy-MM-dd HH:mm:ss}</p>
                     </body>
                   </html>
                   """;
        }
    }


    public abstract class EventHandlerBase
    {
        protected IFormatStrategy _formatStrategy;
        protected string? _lastMessage;

        protected EventHandlerBase(IFormatStrategy strategy)
        {
            _formatStrategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        }

        public void SetStrategy(IFormatStrategy strategy)
        {
            _formatStrategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        }

   
        public void ProcessEvent(MetricEventArgs e)
        {
            var message = FormatMessage(e.EventType, e.Data);
            SendMessage(message);
            LogResult();
        }

  
        protected virtual string FormatMessage(string type, MetricData data)
        {
            _lastMessage = _formatStrategy.Format(type, data);
            return _lastMessage;
        }

 
        protected abstract void SendMessage(string message);

  
        protected virtual void LogResult()
        {
            Console.WriteLine($"[Log] {GetType().Name}: сообщение обработано.");
        }
    }


    public class ConsoleHandler : EventHandlerBase
    {
        public ConsoleHandler(IFormatStrategy strategy) : base(strategy) { }

        protected override void SendMessage(string message)
        {
            Console.WriteLine("========== ConsoleHandler ==========");
            Console.WriteLine(message);
            Console.WriteLine("====================================");
        }

        protected override void LogResult()
        {
            Console.WriteLine("[ConsoleHandler] Уведомление выведено в консоль.\n");
        }
    }

    public class FileHandler : EventHandlerBase
    {
        private readonly string _filePath;

        public FileHandler(IFormatStrategy strategy, string filePath) : base(strategy)
        {
            _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        }

        protected override void SendMessage(string message)
        {
            File.AppendAllText(_filePath, message + Environment.NewLine + new string('-', 80) + Environment.NewLine);
        }

        protected override void LogResult()
        {
            Console.WriteLine($"[FileHandler] Уведомление записано в файл: {_filePath}\n");
        }
    }

    public class EmailHandler : EventHandlerBase
    {
        private readonly string _recipient;

        public EmailHandler(IFormatStrategy strategy, string recipient) : base(strategy)
        {
            _recipient = recipient ?? throw new ArgumentNullException(nameof(recipient));
        }

        protected override void SendMessage(string message)
        {
            Console.WriteLine("========== EmailHandler (имитация) ==========");
            Console.WriteLine($"Кому: {_recipient}");
            Console.WriteLine("Тело письма:");
            Console.WriteLine(message);
            Console.WriteLine("=============================================");
        }

        protected override void LogResult()
        {
            Console.WriteLine($"[EmailHandler] Письмо имитировано для {_recipient}.\n");
        }
    }



    public static class Program
    {
        public static void Main()
        {
            var monitor = new EventMonitor();

            var consoleTextHandler = new ConsoleHandler(new TextFormatStrategy());
            var consoleJsonHandler = new ConsoleHandler(new JsonFormatStrategy());
            var fileHtmlHandler = new FileHandler(new HtmlFormatStrategy(), "alerts.log");
            var emailTextHandler = new EmailHandler(new TextFormatStrategy(), "admin@example.com");

            monitor.OnMetricExceeded += consoleTextHandler.ProcessEvent;
            monitor.OnMetricExceeded += consoleJsonHandler.ProcessEvent;
            monitor.OnMetricExceeded += fileHtmlHandler.ProcessEvent;
            monitor.OnMetricExceeded += emailTextHandler.ProcessEvent;

           
            monitor.CheckMetric("CPU", 45, 80);        
            monitor.CheckMetric("CPU", 91.5, 80);      
            monitor.CheckMetric("Memory", 87, 75);     
            monitor.CheckMetric("Network", 1200, 1000);

    
            consoleTextHandler.SetStrategy(new HtmlFormatStrategy());

            Console.WriteLine("\n=== После смены стратегии у consoleTextHandler ===\n");
            monitor.CheckMetric("Disk", 96, 90);

            Console.WriteLine("Демонстрация завершена.");
        }
    }
}