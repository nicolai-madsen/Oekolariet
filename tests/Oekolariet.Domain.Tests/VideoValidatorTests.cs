using Oekolariet.Domain.Media;

namespace Oekolariet.Domain.Tests;

public class VideoValidatorTests
{
    [Theory]
    [InlineData("8Prg00G7MFo")]
    [InlineData("dQw4w9WgXcQ")]
    [InlineData("a-b_c-d_e-f")] // '-' and '_' are allowed in YouTube ids

    public void Valid_ids_are_accepted(string videoId)
    {
        Assert.True(VideoIdValidator.IsValid(videoId));
    }

    [Theory]
    [InlineData("")] // empty
    [InlineData("8Prg00G7MF")] // 10 chars, one too short
    [InlineData("8Prg00G7MFoo")] // 12 chars, one too long
    [InlineData("https://www.youtube.com/watch?v=8Prg00G7MFo")] // the whole link
    [InlineData("shorts/8Prg00G7MFo")] // the mistake from earlier today
    [InlineData("8Prg00 7MFo")]  // space
    [InlineData("8Prg00/7MFo")] // slash could change the embed URL
    [InlineData("8Prg00G7MFo\n")]
    public void Invalid_ids_are_rejected(string videoId)
    {
        Assert.False(VideoIdValidator.IsValid(videoId));
    }
}
