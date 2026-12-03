using Oekolariet.Domain.Aggregates.MediaFiles;
using static Oekolariet.Domain.Tests.TestData; // shared test data, e.g. CreatedAt

namespace Oekolariet.Domain.Tests;

// Unit tests for MediaFile.Create: an uploaded image must have an id, a type and content
public class MediaFileTests
{
    private static readonly byte[] Png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    // The happy path: valid input gives a media file with all values set
    [Fact]
    public void Create_WithValidInput_SetsAllProperties()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var media = MediaFile.Create(id, "image/png", Png, CreatedAt);

        // Assert
        Assert.Equal(id, media.Id);
        Assert.Equal("image/png", media.ContentType);
        Assert.Equal(Png.Length, media.SizeBytes); // the size comes from the data
        Assert.Equal(Png, media.Data);
        Assert.Equal(CreatedAt, media.CreatedAt);
    }

    [Fact]
    public void Create_WithEmptyId_Throws()
    {
        Assert.Throws<ArgumentException>(() => MediaFile.Create(Guid.Empty, "image/png", Png, CreatedAt));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutContentType_Throws(string contentType)
    {
        Assert.Throws<ArgumentException>(() => MediaFile.Create(Guid.NewGuid(), contentType, Png, CreatedAt));
    }

    [Fact]
    public void Create_WithEmptyData_Throws()
    {
        Assert.Throws<ArgumentException>(() => MediaFile.Create(Guid.NewGuid(), "image/png", new byte[0], CreatedAt));
    }
}
