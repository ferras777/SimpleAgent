using System.IO;
using SimpleAgent.Hosting;
using Xunit;

namespace SealBot.Tests;

public sealed class SubscriptionTests
{
    [Fact]
    public async Task RecreatedConversationSendsSavedSelectionAndKeepsResearchSeparateAsync()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            using var output = new StringWriter();
            var session = new ChatFixture();
            await using (var first = Create(folder.FullName, session, output))
            {
                await first.RestoreProviderAsync();
                Assert.False(first.ApiMode);
                Assert.False(first.ManageLibrary.CanExecute(null));
                Assert.False(first.ManageMemory.CanExecute(null));
                Assert.False(first.Attach.CanExecute(null));
                Assert.False(first.Connect.CanExecute(null));
                Assert.Equal("default", first.Model?.Id);
                first.ChooseModel(first.Models.Last(), "high");
                first.Draft = "Keep this draft";
                await first.SelectProvider.ExecuteAsync("ApiChoice");
                Assert.True(first.ApiMode);
                Assert.True(first.ManageLibrary.CanExecute(null));
                Assert.Equal("Keep this draft", first.Draft);
                await first.SelectProvider.ExecuteAsync("ChatChoice");
            }

            await using var second = Create(folder.FullName, session, output);
            await second.RestoreProviderAsync();
            Assert.Equal("other", second.Model?.Id);
            Assert.Equal("high", second.Effort);
            second.Draft = "Hello";
            await second.Send.ExecuteAsync();
            Assert.Empty(session.Requests);
            Assert.Contains("\"model\":\"other\",\"effort\":\"high\"", output.ToString());
            await second.NewChat.ExecuteAsync();
            Assert.Equal(0, session.Resets);
            Assert.False(second.Transcript.HasContent);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    private static ConversationViewModel Create(string folder, ChatFixture session, StringWriter output)
    {
        const string account = """
            {"id":1,"result":{}}
            {"id":2,"result":{"account":{"type":"chatgpt","email":"a@example.org","planType":"plus"}}}
            """;
        const string catalog = """
            {"id":3,"result":{"data":[{"model":"default","displayName":"Default","isDefault":true},
            {"model":"other","displayName":"Other","isDefault":false,"defaultReasoningEffort":"low",
            "supportedReasoningEfforts":[{"reasoningEffort":"low"},{"reasoningEffort":"high"}]}]}}
            {"id":4,"result":{"rateLimits":{}}}
            """;
        const string turn = """
            {"id":3,"result":{"thread":{"id":"abc"}}}
            {"id":4,"result":{}}
            {"method":"item/completed","params":{"item":{"type":"agentMessage","text":"Hi"}}}
            {"method":"turn/completed","params":{"turn":{"status":"completed"}}}
            """;
        bool first = true;
        return new ConversationViewModel(_ => session, new DesktopFixture(), new SynchronizationContext(), folder, () =>
        {
            string body = first ? turn : catalog.Replace(",\r\n", ",").Replace(",\n", ",");
            first = false;
            return new CodexChat(new StringReader(account + "\n" + body), output);
        });
    }
}
