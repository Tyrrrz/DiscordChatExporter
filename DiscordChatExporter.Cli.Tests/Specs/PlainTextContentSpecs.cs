using System.Threading.Tasks;
using AwesomeAssertions;
using DiscordChatExporter.Cli.Tests.Infra;

namespace DiscordChatExporter.Cli.Tests.Specs;

public class PlainTextContentSpecs
{
    [Test]
    public async Task I_can_export_a_channel_in_the_TXT_format()
    {
        // Act
        var document = await ExportWrapper.ExportAsPlainTextAsync(ChannelIds.DateRangeTestCases);

        // Assert
        document
            .Should()
            .ContainAll(
                "tyrrrz",
                "Hello world",
                "Goodbye world",
                "Foo bar",
                "Hurdle Durdle",
                "One",
                "Two",
                "Three",
                "Yeet"
            );
    }
}
