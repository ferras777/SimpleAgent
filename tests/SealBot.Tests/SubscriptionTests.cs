using System.IO;
using SimpleAgent.Hosting;
using Xunit;

namespace SealBot.Tests;

public sealed class SubscriptionTests
{
    [Fact]
    public async Task RecreatedConversationUsesSavedSelectionAndSharedResearchCommandsAsync()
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
                Assert.True(first.ManageLibrary.CanExecute(null));
                Assert.True(first.ManageMemory.CanExecute(null));
                Assert.True(first.Attach.CanExecute(null));
                Assert.True(first.Connect.CanExecute(null));
                Assert.Equal("default", first.Model?.Id);
                first.ChooseModel(first.Models.Last(), "high");
                var background = await first.TaskProviderAsync();
                Assert.Equal("other", background?.Model);
                Assert.Equal("high", background?.Effort);
                first.Draft = "Keep this draft";
                await first.SelectProvider.ExecuteAsync("ApiChoice");
                Assert.True(first.ApiMode);
                Assert.Null(await first.TaskProviderAsync());
                Assert.Equal("other", background?.Model);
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
            Assert.Equal("Hello", Assert.Single(session.Requests).Text);
            Assert.Equal("other", session.Subscription?.Model);
            Assert.Equal("high", session.Subscription?.Effort);
            await second.NewChat.ExecuteAsync();
            Assert.Equal(1, session.Resets);
            Assert.False(second.Transcript.HasContent);
            Assert.Equal(1, session.Forgets);
            await using var other = Create(folder.FullName, session, output, "b@example.org");
            await other.RestoreProviderAsync();
            Assert.Equal(2, session.Forgets);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    [Fact]
    public async Task TasksWaitForTheRestoredChatGptSelectionAsync()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "provider.txt"), "chatgpt");
            using var output = new StringWriter();
            await using var model = Create(folder.FullName, new ChatFixture(), output);
            Assert.True(model.ApiMode);
            var pending = model.TaskProviderAsync();
            Assert.False(pending.IsCompleted);
            await model.RestoreProviderAsync();
            Assert.Equal("default", (await pending)?.Model);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    private static ConversationViewModel Create(string folder, ChatFixture session, StringWriter output,
        string email = "a@example.org")
    {
        string account = """
            {"id":1,"result":{}}
            {"id":2,"result":{"account":{"type":"chatgpt","email":"EMAIL","planType":"plus"}}}
            """;
        const string catalog = """
            {"id":3,"result":{"data":[{"model":"default","displayName":"Default","isDefault":true},
            {"model":"other","displayName":"Other","isDefault":false,"defaultReasoningEffort":"low",
            "supportedReasoningEfforts":[{"reasoningEffort":"low"},{"reasoningEffort":"high"}]}]}}
            {"id":4,"result":{"rateLimits":{}}}
            """;
        return new ConversationViewModel(_ => session, new DesktopFixture(), new SynchronizationContext(), folder, () =>
        {
            string body = catalog.Replace(",\r\n", ",").Replace(",\n", ",");
            return new CodexChat(new StringReader(account.Replace("EMAIL", email) + "\n" + body), output);
        });
    }
}
