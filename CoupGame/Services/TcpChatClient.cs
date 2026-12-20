using System.Net.Sockets;
using System.Text.Json;
using CoupGame.Shared;


namespace CoupGame.Services;

public sealed class TcpChatClient : IDisposable
{
    private TcpClient? _client;
    private NetworkStream? _stream;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
  
    public event Action<string>? MessageReceived;

   
    public async Task ConnectAsync(string host, int port, string userName, string email)
    {
        if (_client is not null)
        {
            throw new InvalidOperationException( "Клиент уже подключён.");
        }

        var client = new TcpClient();

        try
        {
            await client.ConnectAsync(host, port);

            NetworkStream stream = client.GetStream();

            _client = client;
            _stream = stream;



            var joinMessage = new GameMessage
            {
                Type = "Join",
                Name = userName,
                Email = email
            };

            await SendMessageAsync(JsonSerializer.Serialize(joinMessage));

            _ = ReceiveMessagesAsync();
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public async Task SendMessageAsync(string message)
    {
        if (_stream is null)
        {
            throw new InvalidOperationException(
                "Нет подключения к серверу.");
        }

        await _sendLock.WaitAsync();
        try
        {
            await MessageTransport.SendAsync(_stream, message);
        }
        finally
        {
            _sendLock.Release();
        }
    }
    

    private async Task ReceiveMessagesAsync()
    {
        NetworkStream? stream = _stream;
        try
        {

            while (_stream is not null)
            {
                string? message = await MessageTransport.ReadAsync(_stream);

                if (message is null)
                {
                    break;
                }

                MessageReceived?.Invoke(message);
            }
        }
        catch (IOException)
        {
            if (stream is not null && ReferenceEquals(stream, _stream))
            {
                MessageReceived?.Invoke("Соединение с сервером прервано");
            }
        }
        catch (ObjectDisposedException)
        {
          
        }
        catch (SocketException)
        {
            if (stream is not null && ReferenceEquals(stream, _stream))
            {
                MessageReceived?.Invoke("Cервер оборвал соединение");
            }
        }
        

    }
    public async Task SendActionAsync(string action, string? targetId = null)
    {
        var message = new GameMessage
        {
            Type = "Action",
            Action = action,
            TargetId = targetId
        };

        string json = JsonSerializer.Serialize(message);

        await SendMessageAsync(json);
    }

    public async Task SendStartGameAsync()
    {
        var message = new GameMessage
        {
            Type = "StartGame"
        };

        string json = JsonSerializer.Serialize(message);

        await SendMessageAsync(json);
    }

    public async Task SendChooseCardAsync(int cardIndex)
    {
        var message = new GameMessage
        {
            Type = "ChooseCard",
            CardIndex = cardIndex
        };

        string json = JsonSerializer.Serialize(message);

        await SendMessageAsync(json);
    }

    public async Task SendReactionAsync(string reaction, string? role = null)
    {
        var message = new GameMessage
        {
            Type = reaction,
            Role = role
        };

        string json = JsonSerializer.Serialize(message);

        await SendMessageAsync(json);
    }

    public void Dispose()
    {
        _stream?.Dispose();
        _client?.Dispose();

        _stream = null;
        _client = null;


    }
   
}