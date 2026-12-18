using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ChatApp.Model
{
    public partial class ChatConnector
    {


        private Socket socket;
        private NetworkStream stream;
        private StreamReader sr;
        private StreamWriter sw;
        private String? otherName;

        public event Action<ProtocolMessage>? MessageReceived;
        public event Action? Disconnected;

        private bool isClosed;
        private bool closedByLocal;

        public ChatConnector(Socket socket)
        {
            this.socket = socket;
            stream = new NetworkStream(socket);
            sw = new StreamWriter(stream) { AutoFlush = true };
            sr = new StreamReader(stream);

        }


        public async Task SendAsync(ProtocolMessage message) //Needs an IOException catch if connection is dead
        {
            if (isClosed) return;
            string json = JsonSerializer.Serialize<ProtocolMessage>(message);
            await sw.WriteLineAsync(json);
        }



        public async Task ReceiveAsync()
        {
            try
            {
                while (!isClosed)
                {
                    try
                    {
                        string? line = await sr.ReadLineAsync();
                        if (line == null)
                        {
                            break;
                        }
                        var message = JsonSerializer.Deserialize<ProtocolMessage>(line);
                        if (message == null)
                        {
                            throw new ChatProtocolException("Deserialized ProtocolMessage is null");
                        }
                        if (message.Messagetype == ProtocolMessage.MessageType.NA)
                        {
                            throw new ChatProtocolException("Received message with MessageType.NA");
                        }
                        MessageReceived?.Invoke(message);
                    }
                    catch (JsonException) //Invalid input does not kill the connection
                    {
                        Debug.WriteLine("A JSON Exception occurred, " + "\n" +
                                        "something is wrong with the text and the message could not be deserialized. " +
                                        "\n" + "Skipping message");
                    }
                    catch (ChatProtocolException)
                    {
                        Debug.WriteLine("A ChatProtocolException occurred:\n" +
                                        "The message did not follow the protocol rules." + "\n" + "Skipping message");
                    }
                }
            }
            catch (IOException)
            {
                //Connection has dropped
                Debug.WriteLine("A network error occurred, reciever shutting down...");
            }
            catch (ObjectDisposedException)
            {
                isClosed = true; //Kills the receiver loop
                Debug.WriteLine("Close was called on the receiver, shutting down...");
            }
            finally
            {
                bool endedByOtherSide = !isClosed;
                Close();
                if (endedByOtherSide) Disconnected?.Invoke();
            }
        }
        public void Close()
        {
            if (isClosed) return;
            isClosed = true;
            closedByLocal = true;
            sr.Dispose();
            sw.Dispose();
            socket?.Dispose();
            stream.Close();
        }
    }
}