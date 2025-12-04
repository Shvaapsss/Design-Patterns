using System;
using System.Collections.Generic;

// ------------------------------
// Модели
// ------------------------------
public class EngineMutable
{
    public string? Model { get; set; }
    public int HorsePower { get; set; }
    public double Capacity { get; set; }

    public void Validate()
    {
        if (string.IsNullOrEmpty(Model))
            throw new InvalidOperationException("Engine model cannot be empty.");
        if (HorsePower <= 0)
            throw new InvalidOperationException("HorsePower must be positive.");
        if (Capacity < 0)
            throw new InvalidOperationException("Capacity must be non-negative.");
    }
}

public sealed class CarMutable
{
    public string? Make { get; set; }
    public string? Model { get; set; }
    public int Year { get; set; }
    public EngineMutable? Engine { get; set; }

    public void Validate()
    {
        if (string.IsNullOrEmpty(Make))
            throw new InvalidOperationException("Car Make cannot be empty.");
        if (string.IsNullOrEmpty(Model))
            throw new InvalidOperationException("Car Model cannot be empty.");
        if (Year < 1886)
            throw new InvalidOperationException("Invalid Year.");
        Engine?.Validate();
    }
}

public sealed class EngineImmutable
{
    public string Model { get; }
    public int HorsePower { get; }
    public double Capacity { get; }

    public EngineImmutable(string model, int horsePower, double capacity)
    {
        Model = model;
        HorsePower = horsePower;
        Capacity = capacity;
    }
}

public sealed class CarImmutable
{
    public string Make { get; }
    public string Model { get; }
    public int Year { get; }
    public EngineImmutable Engine { get; }

    public CarImmutable(string make, string model, int year, EngineImmutable engine)
    {
        Make = make;
        Model = model;
        Year = year;
        Engine = engine;
    }
}

// ------------------------------
// Билдеры
// ------------------------------
public class EngineBuilder
{
    private readonly EngineMutable _engine = new EngineMutable();

    public EngineBuilder SetModel(string model) { _engine.Model = model; return this; }
    public EngineBuilder SetHorsePower(int hp) { _engine.HorsePower = hp; return this; }
    public EngineBuilder SetCapacity(double capacity) { _engine.Capacity = capacity; return this; }

    public EngineMutable BuildMutable()
    {
        _engine.Validate();
        return _engine;
    }

    public EngineImmutable BuildImmutable()
    {
        _engine.Validate();
        return new EngineImmutable(_engine.Model!, _engine.HorsePower, _engine.Capacity);
    }
}

public class CarBuilder
{
    private readonly CarMutable _car = new CarMutable();
    private EngineBuilder _engineBuilder = new EngineBuilder();

    public CarBuilder SetMake(string make) { _car.Make = make; return this; }
    public CarBuilder SetModel(string model) { _car.Model = model; return this; }
    public CarBuilder SetYear(int year) { _car.Year = year; return this; }

    public CarBuilder ConfigureEngine(Action<EngineBuilder> config)
    {
        config(_engineBuilder);
        _car.Engine = _engineBuilder.BuildMutable();
        return this;
    }

    public CarMutable BuildMutable()
    {
        _car.Validate();
        return _car;
    }

    public CarImmutable BuildImmutable()
    {
        _car.Validate();
        var engineImmutable = _engineBuilder.BuildImmutable();
        return new CarImmutable(_car.Make!, _car.Model!, _car.Year, engineImmutable);
    }
}

// ------------------------------
// Scope-паттерн: Флот машин
// ------------------------------
public class FleetBuilder
{
    private readonly List<CarMutable> _cars = new();

    public FleetBuilder AddCar(Action<CarBuilder> configureCar)
    {
        var builder = new CarBuilder();
        configureCar(builder);
        _cars.Add(builder.BuildMutable());
        return this;
    }

    public List<CarMutable> Build() => _cars;
}

// ------------------------------
// Пример использования
// ------------------------------
class Program
{
    static void Main()
    {
        // Mutable версия
        var b = new CarBuilder();
        b.SetMake("Toyota");
        b.SetYear(2023);
        
        var carMutable = (new CarBuilder())
            .SetMake("Toyota")
            .SetModel("Supra")
            .SetYear(2023)
            .ConfigureEngine(e => e.SetModel("2JZ").SetHorsePower(320).SetCapacity(3.0))
            .BuildMutable();

        Console.WriteLine($"Mutable Car: {carMutable.Make} {carMutable.Model}, Engine: {carMutable.Engine!.Model}");

        // Immutable версия
        var carImmutable = new CarBuilder()
            .SetMake("Nissan")
            .SetModel("GT-R")
            .SetYear(2024)
            .ConfigureEngine(e => e.SetModel("VR38DETT").SetHorsePower(600).SetCapacity(3.8))
            .BuildImmutable();

        Console.WriteLine($"Immutable Car: {carImmutable.Make} {carImmutable.Model}, Engine: {carImmutable.Engine.Model}");

        // Scope / флот
        var fleet = new FleetBuilder()
            .AddCar(c => c.SetMake("Tesla").SetModel("Model S").SetYear(2025)
                          .ConfigureEngine(e => e.SetModel("Electric").SetHorsePower(1020).SetCapacity(0)))
            .AddCar(c => c.SetMake("BMW").SetModel("M3").SetYear(2023)
                          .ConfigureEngine(e => e.SetModel("S58").SetHorsePower(510).SetCapacity(3.0)))
            .Build();

        Console.WriteLine("Fleet cars:");
        foreach (var car in fleet)
        {
            Console.WriteLine($"{car.Make} {car.Model}, Engine: {car.Engine!.Model}");
        }
    }
}
