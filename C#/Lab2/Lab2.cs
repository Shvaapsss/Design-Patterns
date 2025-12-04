// Полная реализация лабораторной работы: обобщённый Pipeline с паттернами
// - Абстракция, Полиморфизм, Адаптер, Strategy, Декоратор, Singleton
// - Интроспекция (Describe), Data-oriented шаги, вложенные Pipeline, Chain of Responsibility
// - Утилиты: ReplaceFirstInstance, ReplaceAll, WrapAll, MoveTo
// - Демонстрация с 2-мя контекстами и простые unit-тесты (NUnit-style)

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;  
using System.Diagnostics;

namespace PipelineLab
{
    // ---------- Общий контекст и интерфейсы ----------

    // Базовый контекст: содержит флаг IsDone для цепочки ответственности
    public class PipelineContext
    {
        public bool IsDone { get; set; } = false;
        // Дополнительные поля можно добавлять в конкретных реализациях контекста
    }

    // Интерфейс шага конвейера (Generic)
    public interface IPipelineStep<TContext> where TContext : PipelineContext
    {
        string Name { get; }
        void Execute(TContext context);
        void Describe(StringBuilder sb);
    }

    // ---------- Pipeline ----------

    public class Pipeline<TContext> where TContext : PipelineContext
    {
        private readonly List<IPipelineStep<TContext>> _steps = new List<IPipelineStep<TContext>>();

        public IReadOnlyList<IPipelineStep<TContext>> Steps => _steps;

        public Pipeline() { }

        public void Add(IPipelineStep<TContext> step) => _steps.Add(step);
        public void Insert(int index, IPipelineStep<TContext> step) => _steps.Insert(index, step);
        public void Remove(IPipelineStep<TContext> step) => _steps.Remove(step);

        public void Execute(TContext context)
        {
            foreach (var step in _steps)
            {
                if (context.IsDone) break; // Chain of Responsibility: stop if done
                step.Execute(context);
            }
        }

        // Интроспекция: добавить описание всех шагов в StringBuilder
        public void Describe(StringBuilder sb)
        {
            sb.AppendLine($"Pipeline<{typeof(TContext).Name}>: {_steps.Count} steps");
            for (int i = 0; i < _steps.Count; i++)
            {
                sb.Append($"[{i}] ");
                _steps[i].Describe(sb);
            }
        }

        // Утилиты для изменения массива шагов
        public bool ReplaceFirstInstance(Type typeToReplace, IPipelineStep<TContext> newStep)
        {
            var idx = _steps.FindIndex(s => s.GetType() == typeToReplace || typeToReplace.IsAssignableFrom(s.GetType()));
            if (idx < 0) return false;
            _steps[idx] = newStep;
            return true;
        }

        public int ReplaceAll(Type typeToReplace, IPipelineStep<TContext> newStep)
        {
            int replaced = 0;
            for (int i = 0; i < _steps.Count; i++)
            {
                if (typeToReplace.IsAssignableFrom(_steps[i].GetType()))
                {
                    _steps[i] = newStep;
                    replaced++;
                }
            }
            return replaced;
        }

        public void WrapAll(Type typeToWrap, Func<IPipelineStep<TContext>, IPipelineStep<TContext>> wrapFunc)
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                if (typeToWrap.IsAssignableFrom(_steps[i].GetType()))
                {
                    _steps[i] = wrapFunc(_steps[i]);
                }
            }
        }

        public bool MoveTo(Type typeToMove, int index)
        {
            var idx = _steps.FindIndex(s => typeToMove.IsAssignableFrom(s.GetType()));
            if (idx < 0) return false;
            var item = _steps[idx];
            _steps.RemoveAt(idx);
            if (index < 0) index = 0;
            if (index > _steps.Count) index = _steps.Count;
            _steps.Insert(index, item);
            return true;
        }
    }

    // ---------- Примеры контекстов (используем 2 разных вида контекста) ----------

    // Текстовый контекст — идеально подходит для pipeline, обрабатывающего строки
    public class TextContext : PipelineContext
    {
        public string Text { get; set; }
        public List<string> Log { get; } = new List<string>();
    }

    // Игровой контекст — имитируем изменения игрового состояния
    public class GameContext : PipelineContext
    {
        public int Health { get; set; }
        public int Score { get; set; }
        public List<string> Events { get; } = new List<string>();
    }

    // ---------- Примитивные шаги (Data-Oriented) ----------

    // Это шаг, манипулирующий полями контекста как данными
    public class AppendTextStep : IPipelineStep<TextContext>
    {
        public string Name { get; }
        private readonly string _toAppend;

        public AppendTextStep(string name, string toAppend)
        {
            Name = name;
            _toAppend = toAppend;
        }

        public void Execute(TextContext context)
        {
            context.Text += _toAppend;
            context.Log.Add($"{Name}: appended '{_toAppend}'");
        }

        public void Describe(StringBuilder sb)
        {
            sb.AppendLine($"{Name} (AppendText: '{_toAppend}')");
        }
    }

    public class ReplaceTextStep : IPipelineStep<TextContext>
    {
        public string Name { get; }
        private readonly string _from;
        private readonly string _to;

        public ReplaceTextStep(string name, string from, string to)
        {
            Name = name;
            _from = from; _to = to;
        }

        public void Execute(TextContext context)
        {
            context.Text = context.Text.Replace(_from, _to);
            context.Log.Add($"{Name}: replaced '{_from}' with '{_to}'");
        }

        public void Describe(StringBuilder sb)
        {
            sb.AppendLine($"{Name} (ReplaceText: '{_from}' -> '{_to}')");
        }
    }

    // Game steps
    public class DamageStep : IPipelineStep<GameContext>
    {
        public string Name { get; }
        private readonly int _damage;
        public DamageStep(string name, int damage)
        {
            Name = name; _damage = damage;
        }
        public void Execute(GameContext context)
        {
            context.Health -= _damage;
            context.Events.Add($"{Name}: took {_damage} damage, health now {context.Health}");
            if (context.Health <= 0)
            {
                context.Events.Add($"{Name}: character died");
                context.IsDone = true; // остановка дальнейших шагов
            }
        }
        public void Describe(StringBuilder sb) => sb.AppendLine($"{Name} (Damage {_damage})");
    }

    public class AddScoreStep : IPipelineStep<GameContext>
    {
        public string Name { get; }
        private readonly int _score;
        public AddScoreStep(string name, int score) { Name = name; _score = score; }
        public void Execute(GameContext context)
        {
            context.Score += _score;
            context.Events.Add($"{Name}: +{_score} score (now {context.Score})");
        }
        public void Describe(StringBuilder sb) => sb.AppendLine($"{Name} (AddScore {_score})");
    }

    // ---------- Strategy pattern: передача действия как параметра ----------
    public interface ITextTransformStrategy
    {
        string Transform(string input);
    }

    public class UppercaseStrategy : ITextTransformStrategy { public string Transform(string input) => input.ToUpperInvariant(); }
    public class TrimStrategy : ITextTransformStrategy { public string Transform(string input) => input.Trim(); }

    public class StrategyStep : IPipelineStep<TextContext>
    {
        public string Name { get; }
        private readonly ITextTransformStrategy _strategy;
        public StrategyStep(string name, ITextTransformStrategy strategy) { Name = name; _strategy = strategy; }
        public void Execute(TextContext context)
        {
            context.Text = _strategy.Transform(context.Text);
            context.Log.Add($"{Name}: applied strategy {_strategy.GetType().Name}");
        }
        public void Describe(StringBuilder sb) => sb.AppendLine($"{Name} (Strategy: {_strategy.GetType().Name})");
    }

    // ---------- Adapter pattern: адаптация старого негeneric шага к generic интерфейсу ----------
    // Существующий (старый) шаг, который работает с object-ом
    public interface IOldStep
    {
        string GetName();
        void Run(object context);
    }

    public class OldLoggerStep : IOldStep
    {
        private readonly string _msg;
        public OldLoggerStep(string msg) { _msg = msg; }
        public string GetName() => "OldLogger";
        public void Run(object context)
        {
            // Примитивная логика: если есть свойство Log или Events — добавим туда
            var type = context.GetType();
            var propLog = type.GetProperty("Log")?.GetValue(context) as IList<string>;
            var propEvents = type.GetProperty("Events")?.GetValue(context) as IList<string>;
            var s = $"OldLogger: {_msg} (on {type.Name})";
            propLog?.Add(s);
            propEvents?.Add(s);
        }
    }

    // Adapter: превращает IOldStep в IPipelineStep<TContext>
    public class OldStepAdapter<TContext> : IPipelineStep<TContext> where TContext : PipelineContext
    {
        private readonly IOldStep _old;
        public string Name => _old.GetName();
        public OldStepAdapter(IOldStep old) { _old = old; }
        public void Execute(TContext context) => _old.Run(context);
        public void Describe(StringBuilder sb) => sb.AppendLine($"{Name} (Adapter for { _old.GetType().Name})");
    }

    // ---------- Decorator pattern: оборачивание шагов ----------
    // Базовый декоратор для IPipelineStep<T>
    public abstract class StepDecorator<TContext> : IPipelineStep<TContext> where TContext : PipelineContext
    {
        protected readonly IPipelineStep<TContext> _inner;
        public abstract string Name { get; }
        protected StepDecorator(IPipelineStep<TContext> inner) { _inner = inner; }
        public abstract void Execute(TContext context);
        public virtual void Describe(StringBuilder sb)
        {
            sb.AppendLine($"{Name} (decorates {_inner.GetType().Name})");
            sb.Append(" -> ");
            _inner.Describe(sb);
        }
    }

    // Декоратор логирования
    public class LoggingDecorator<TContext> : StepDecorator<TContext> where TContext : PipelineContext
    {
        public override string Name => "LoggingDecorator";
        public LoggingDecorator(IPipelineStep<TContext> inner) : base(inner) { }
        public override void Execute(TContext context)
        {
            // before
            if (context is TextContext t) t.Log.Add($"{Name}: before {_inner.Name}");
            if (context is GameContext g) g.Events.Add($"{Name}: before {_inner.Name}");
            // execute
            _inner.Execute(context);
            // after
            if (context is TextContext t2) t2.Log.Add($"{Name}: after {_inner.Name}");
            if (context is GameContext g2) g2.Events.Add($"{Name}: after {_inner.Name}");
        }
    }

    // Декоратор времени выполнения
    public class TimingDecorator<TContext> : StepDecorator<TContext> where TContext : PipelineContext
    {
        public override string Name => "TimingDecorator";
        public TimingDecorator(IPipelineStep<TContext> inner) : base(inner) { }
        public override void Execute(TContext context)
        {
            var sw = Stopwatch.StartNew();
            _inner.Execute(context);
            sw.Stop();
            if (context is TextContext t) t.Log.Add($"{Name}: {_inner.Name} took {sw.ElapsedMilliseconds}ms");
            if (context is GameContext g) g.Events.Add($"{Name}: {_inner.Name} took {sw.ElapsedMilliseconds}ms");
        }
    }

    // ---------- Вложенный Pipeline как шаг ----------
    public class NestedPipelineStep<TContext> : IPipelineStep<TContext> where TContext : PipelineContext
    {
        public string Name { get; }
        private readonly Pipeline<TContext> _innerPipeline;
        public NestedPipelineStep(string name, Pipeline<TContext> inner)
        {
            Name = name; _innerPipeline = inner;
        }
        public void Execute(TContext context) => _innerPipeline.Execute(context);
        public void Describe(StringBuilder sb)
        {
            sb.AppendLine($"{Name} (Nested Pipeline)");
            _innerPipeline.Describe(sb);
        }
    }

    // ---------- Singleton pattern: статические экземпляры простых шагов ----------
    public static class SingletonSteps
    {
        public static readonly AppendTextStep AppendHello = new AppendTextStep("AppendHello", " Hello");
        public static readonly AppendTextStep AppendWorld = new AppendTextStep("AppendWorld", " World");
        // Для GameContext
        public static readonly AddScoreStep Add10 = new AddScoreStep("Add10", 10);
    }

    // ---------- Демонстрация использования в Main ----------
    public static class Demo
    {
        public static void Run()
        {
            Console.WriteLine("=== Text Pipeline Demo ===");
            var textPipeline = new Pipeline<TextContext>();
            textPipeline.Add(SingletonSteps.AppendHello);
            textPipeline.Add(SingletonSteps.AppendWorld);
            textPipeline.Add(new StrategyStep("UpperCase", new UppercaseStrategy()));
            textPipeline.Add(new OldStepAdapter<TextContext>(new OldLoggerStep("from old system")));

            // Wrap all AppendTextStep with logging decorator
            textPipeline.WrapAll(typeof(AppendTextStep), s => new LoggingDecorator<TextContext>(s));

            var tc = new TextContext { Text = "Start" };
            textPipeline.Execute(tc);

            var sb = new StringBuilder();
            textPipeline.Describe(sb);
            Console.WriteLine(sb.ToString());
            Console.WriteLine("Result text: " + tc.Text);
            Console.WriteLine("Logs:");
            foreach (var l in tc.Log) Console.WriteLine("  " + l);

            Console.WriteLine();
            Console.WriteLine("=== Game Pipeline Demo ===");
            var gamePipeline = new Pipeline<GameContext>();
            gamePipeline.Add(new DamageStep("EnemyHit", 30));
            gamePipeline.Add(SingletonSteps.Add10);
            gamePipeline.Add(new DamageStep("Trap", 80)); // убьёт персонажа и остановит конвейер
            gamePipeline.Add(new AddScoreStep("PostDeathScore", 100)); // не выполнится если IsDone

            var gc = new GameContext { Health = 100, Score = 0 };
            gamePipeline.Execute(gc);

            var gsb = new StringBuilder();
            gamePipeline.Describe(gsb);
            Console.WriteLine(gsb.ToString());
            Console.WriteLine("Health: " + gc.Health + ", Score: " + gc.Score);
            Console.WriteLine("Events:");
          //  foreach (var e in gc.Events) Console.Write(e + ", ");
            for (int i = 0; i < gc.Events.Count; i++) {
                var e = gc.Events[i];
                if (i != gc.Events.Count) {
                    Console.Write(e + ", ");
                }
                else {
                    Console.Write(e);
                }
            }
            // Демонстрация ReplaceFirstInstance / ReplaceAll / MoveTo
            Console.WriteLine();
            Console.WriteLine("=== Modifying Pipeline ===");
            var p = new Pipeline<TextContext>();
            p.Add(new AppendTextStep("A1", "a"));
            p.Add(new AppendTextStep("A2", "b"));
            p.Add(new ReplaceTextStep("R1", "a", "A"));
            p.Add(new AppendTextStep("A3", "c"));

            p.ReplaceFirstInstance(typeof(AppendTextStep), new AppendTextStep("A1-Replaced", "X"));
            p.ReplaceAll(typeof(ReplaceTextStep), new ReplaceTextStep("R1-Replaced", "b", "B"));
            p.MoveTo(typeof(AppendTextStep), 0);

            var demoCtx = new TextContext { Text = "" };
            p.Execute(demoCtx);
            Console.WriteLine("Demo pipeline text: " + demoCtx.Text);
            Console.WriteLine("Demo pipeline log: " + string.Join(", ", demoCtx.Log));

            // Показать интроспекцию: печать шагов
            var desc = new StringBuilder();
            p.Describe(desc);
            Console.WriteLine(desc.ToString());
        }
    }

    // ---------- Unit tests (NUnit) - разместите в отдельном тестовом проекте ----------
    /*
    using NUnit.Framework;

    [TestFixture]
    public class PipelineTests
    {
        [Test]
        public void TextPipeline_AppendAndUppercase_Works()
        {
            var p = new Pipeline<TextContext>();
            p.Add(new AppendTextStep("app", " hello"));
            p.Add(new StrategyStep("up", new UppercaseStrategy()));
            var ctx = new TextContext { Text = "start" };
            p.Execute(ctx);
            Assert.AreEqual("start HELLO", ctx.Text);
        }

        [Test]
        public void GamePipeline_StopsOnDeath()
        {
            var p = new Pipeline<GameContext>();
            p.Add(new DamageStep("d1", 50));
            p.Add(new DamageStep("d2", 60));
            var ctx = new GameContext { Health = 100 };
            p.Execute(ctx);
            Assert.IsTrue(ctx.IsDone);
            Assert.LessOrEqual(ctx.Health, 0);
        }

        [Test]
        public void ReplaceAll_ReplacesCorrectly()
        {
            var p = new Pipeline<TextContext>();
            p.Add(new AppendTextStep("a1","x"));
            p.Add(new ReplaceTextStep("r1","x","y"));
            int replaced = p.ReplaceAll(typeof(ReplaceTextStep), new ReplaceTextStep("r2","x","z"));
            Assert.AreEqual(1, replaced);
        }
    }
    */

    // ---------- Program entry point (для запуска демонстрации) ----------
    class Program
    {
        static void Main(string[] args)
        {
            Demo.Run();
            Console.WriteLine("\nDemo finished. Press any key to exit...");
            Console.ReadKey();
        }
    }
}
