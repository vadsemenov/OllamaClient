using Microsoft.Extensions.AI;

//Для запуска кода необходимо установить Ollama и модель ИИ - "ollama pull phi4-mini"
try
{
	//Создаем клиента для Ollama. По умолчанию Ollama запускается по адресу - "http://localhost:11434/"
	using IChatClient client = new OllamaChatClient(new Uri("http://localhost:11434/"), "phi4-mini");
	
	//Для простоты создаем обертку при помощи паттерна Фасад
	using var facade = new ChatFacade(client);
	await facade.Run();
}
catch (Exception exception)
{
	//Если что-то пошло не так
	Console.WriteLine(exception.Message);
}

/// <summary>
/// Обертка для запуска программы
/// </summary>
public class ChatFacade : IDisposable
{
	private readonly IChatClient _client;
	private readonly RequestResponseService _requestResponseService;
	private readonly ConsoleService _consoleService;
	private readonly string _currentQuery = string.Empty;
	private const string ExitAi = "/exitAI";
	public ChatFacade(IChatClient client)
	{
		_client = client;
		_requestResponseService = new(_client);
		_consoleService = new();
	}
	
	public async Task Run()
	{
		//Запускаем в цикле запрос к ИИ - ответ от ИИ
		while (true)
		{
			//Получаем с консоли запрос
			var queryMessage = _consoleService.GetQueryFromConsole();
			
			//Если команда на выход, то завершаем
			if (queryMessage == ExitAi)
				break;
			
			//Получаем ответ от ИИ
			var response = _requestResponseService.GetMessageResponseStream(queryMessage);
			
			//Выводим ответ от ИИ на консоль
			await _consoleService.PrintResponseToConsoleAsync(response);
		}
	}
	
	public void Dispose()
	{
		//Не забываем чистить ресурсы при завершении
		_client.Dispose();
	}
}

/// <summary>
/// Непосредственно сервис для запросов клиента к ИИ
/// Самая главная часть программы
/// </summary>
public class RequestResponseService
{
	private readonly IChatClient _client;
	
	public RequestResponseService(IChatClient client)
	{
		_client = client;
	}
	
	/// <summary>
	/// Метод для запросов клиента к ИИ
	/// </summary>
	/// <param name="queryMessage">Запрос к ИИ</param>
	/// <returns>Ответ от ИИ</returns>
	public IAsyncEnumerable<ChatResponseUpdate> GetMessageResponseStream(string queryMessage)
	{
		//Посылаем наш запрос ИИ модели(то есть Ollama)
		// и получаем IAsyncEnumerable
		return _client.GetStreamingResponseAsync(queryMessage);
	}
}

/// <summary>
/// Сервис для работы с консолью
/// </summary>
public class ConsoleService
{
	/// <summary>
	/// Метод получения запроса с консоли
	/// </summary>
	/// <returns>Возвращает строку запроса</returns>
	public string GetQueryFromConsole()
	{
		var queryString = string.Empty;
		
		while (string.IsNullOrEmpty(queryString))
		{
			Console.Write("Напиши запрос к LLM: ");
			
			queryString = Console.ReadLine();
		}
		
		return queryString;
	}
	
	/// <summary>
	/// Метод для печати ответа ИИ модели
	/// </summary>
	/// <param name="response">Ответ от ИИ для печати на консоль</param>
	public async Task PrintResponseToConsoleAsync(IAsyncEnumerable<ChatResponseUpdate> response)
	{
		//Так как используется IAsyncEnumerable, в коде пишем await foreach - асинхронный перебор
		//с ожиданием получения строки ответа, и вывод на консоль.
		await foreach (var item in response)
		{
			Console.Write(item);
		}
		
		Console.Write(Environment.NewLine);
	}
}
