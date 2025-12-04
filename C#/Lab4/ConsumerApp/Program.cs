using MyDynamicContextLib;

class Program
{
    static void Main()
    {
        // Регистрируем ключ
        var localeKey = KeyRegistry.Register<string>("User.Locale");

        // Создаём сущность
        var entity = new Entity();

        // Записываем данные
        // entity.Context.Set(localeKey.Name, "ru-RU");
        entity.Context.Set(localeKey.Name, 2);

        if (entity.Context.TryGet<int>(localeKey, out int locale))
        {
            Console.WriteLine("OK: " + locale);
        }
        else
        {
            Console.WriteLine("ERROR: значение не найдено");
        }

        // // Проверка конфликта типов
        // try
        // {
        //     var badKey = KeyRegistry.Register<int>("User.Locale");
        // }
        // catch (Exception ex)
        // {
        //     Console.WriteLine("Ожидаемая ошибка: " + ex.Message);
        // }
    }
}
