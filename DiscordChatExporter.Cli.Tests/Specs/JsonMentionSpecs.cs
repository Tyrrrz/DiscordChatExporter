using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using DiscordChatExporter.Cli.Tests.Infra;
using DiscordChatExporter.Core.Discord;

namespace DiscordChatExporter.Cli.Tests.Specs;

public class JsonMentionSpecs
{
    [Test]
    public async Task I_can_export_a_channel_that_contains_a_message_with_a_user_mention()
    {
        // Act
        var message = await ExportWrapper.GetMessageAsJsonAsync(
            ChannelIds.MentionTestCases,
            Snowflake.Parse("866458840245076028")
        );

        // Assert
        message.GetProperty("content").GetString().Should().Be("User mention: @Tyrrrz");

        message
            .GetProperty("mentions")
            .EnumerateArray()
            .Select(j => j.GetProperty("id").GetString())
            .Should()
            .Contain("128178626683338752");
    }

    [Test]
    public async Task I_can_export_a_channel_that_contains_a_message_with_a_text_channel_mention()
    {
        // Act
        var message = await ExportWrapper.GetMessageAsJsonAsync(
            ChannelIds.MentionTestCases,
            Snowflake.Parse("866459040480624680")
        );

        // Assert
        message
            .GetProperty("content")
            .GetString()
            .Should()
            .Be("Text channel mention: #mention-tests");
    }

    [Test]
    public async Task I_can_export_a_channel_that_contains_a_message_with_a_voice_channel_mention()
    {
        // Act
        var message = await ExportWrapper.GetMessageAsJsonAsync(
            ChannelIds.MentionTestCases,
            Snowflake.Parse("866459175462633503")
        );

        // Assert
        message
            .GetProperty("content")
            .GetString()
            .Should()
            .Be("Voice channel mention: #general [voice]");
    }

    [Test]
    public async Task I_can_export_a_channel_that_contains_a_message_with_a_role_mention()
    {
        // Act
        var message = await ExportWrapper.GetMessageAsJsonAsync(
            ChannelIds.MentionTestCases,
            Snowflake.Parse("866459254693429258")
        );

        // Assert
        message.GetProperty("content").GetString().Should().Be("Role mention: @Role 1");
    }

    [Test]
    public async Task I_can_export_a_channel_that_contains_a_message_with_a_thread_mention()
    {
        // Act
        var message = await ExportWrapper.GetMessageAsJsonAsync(
            ChannelIds.MentionTestCases,
            Snowflake.Parse("1474874276828938290")
        );

        // Assert
        message
            .GetProperty("content")
            .GetString()
            .Should()
            .Be("Thread mention: #Thread starting message");
    }
}
