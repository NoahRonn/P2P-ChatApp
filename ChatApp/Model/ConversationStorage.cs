using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ChatApp.Model
{
    public class ConversationStorage
    {
        private static readonly string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ChatApp");

        private static readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);

        public ConversationStorage()
        {
            Directory.CreateDirectory(folder);
        }

        private static string MessageFile(Guid id) => Path.Combine(folder, id.ToString() + ".jsonl");
        private static string MetaFile(Guid id) => Path.Combine(folder, id.ToString() + ".meta.json");

        public async Task FileSaver(Guid id, ChatLine line)
        {
            string json = JsonSerializer.Serialize(line) + Environment.NewLine;

            await gate.WaitAsync();
            try
            {
                await File.AppendAllTextAsync(MessageFile(id), json);
            }
            catch (IOException ex)
            {
                throw new StorageException("Could not save the message.", ex);
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<List<ChatLine>> FileLoader(Guid id)
        {
            var lines = new List<ChatLine>();
            string file = MessageFile(id);
            if (!File.Exists(file)) return lines;

            string[] rawLines;
            await gate.WaitAsync();
            try
            {
                rawLines = await File.ReadAllLinesAsync(file);
            }
            catch (IOException ex)
            {
                throw new StorageException("The file could not be opened.");
            }
            finally
            {
                gate.Release();
            }

            foreach (string raw in rawLines)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                try
                {
                    ChatLine? line = JsonSerializer.Deserialize<ChatLine>(raw);
                    if (line != null) lines.Add(line);
                }
                catch (JsonException)
                {
                    Debug.WriteLine("One line was unreadable, skipping...");
                }
            }
            return lines;
        }

        // ---------------------------------------------------------------------------------------------
        public async Task<List<Conversation>> GetConversations()
        {
            var result = new List<Conversation>();

            foreach (string file in Directory.GetFiles(folder, "*.meta.json"))
            {
                try
                {
                    string json = await File.ReadAllTextAsync(file);
                    Conversation? conversation = JsonSerializer.Deserialize<Conversation>(json);
                    if (conversation != null) result.Add(conversation);
                }
                catch (JsonException)
                {

                    Debug.WriteLine("Some details of the file were damaged, skipped line");
                }
                catch (IOException)
                {

                    Debug.WriteLine("Could not read a details file, skipped");
                }
            }
            return result;
        }

        // -----------------------------------------------------------------------------------------------
        public async Task SaveConversation(Conversation conversation)
        {
            string json = JsonSerializer.Serialize(conversation, new JsonSerializerOptions { WriteIndented = true });

            await gate.WaitAsync();
            try
            {
                await File.WriteAllTextAsync(MetaFile(conversation.Id), json);
            }
            catch (IOException ex)
            {
                throw new StorageException("Could not save the conversation details.", ex);
            }
            finally
            {
                gate.Release();
            }
        }
    }
}