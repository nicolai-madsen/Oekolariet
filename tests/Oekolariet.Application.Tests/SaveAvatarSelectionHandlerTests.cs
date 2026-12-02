using Moq;
using Oekolariet.Application.Avatars;
using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Domain.Aggregates.Avatars;

namespace Oekolariet.Application.Tests;

public class SaveAvatarSelectionHandlerTests
{
    private readonly Mock<IAvatarRepository> _avatars = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly List<Avatar> _catalog;
    private readonly SaveAvatarSelectionHandler _handler;

    public SaveAvatarSelectionHandlerTests()
    {
        string[] keys = ["odder", "egern", "froe", "graevling", "pindsvin", "raev"];

        _catalog = keys
            .Select(key => Avatar.Create(key, key, $"images/{key}.png"))
            .ToList();

        // Start with five selected avatars and one available replacement.
        foreach (var avatar in _catalog)
        {
            avatar.SetActive(avatar.Key != "raev");
        }

        _avatars.Setup(repo => repo.GetAllForUpdateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_catalog);

        _handler = new SaveAvatarSelectionHandler(_avatars.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task HandleAsync_FiveExistingKeys_ReplacesSelectionAndSavesOnce()
    {
        string[] selectedKeys = ["odder", "egern", "graevling", "pindsvin", "raev"];

        await _handler.HandleAsync(selectedKeys, CancellationToken.None);

        var activeKeys = _catalog.Where(avatar => avatar.IsActive)
            .Select(avatar => avatar.Key)
            .OrderBy(key => key)
            .ToArray();

        Assert.Equal(selectedKeys.OrderBy(key => key).ToArray(), activeKeys);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("odder,egern,froe,graevling")]                 // Too few
    [InlineData("odder,egern,froe,graevling,pindsvin,raev")]   // Too many
    [InlineData("odder,egern,froe,graevling,froe")]            // Duplicate
    [InlineData("odder,egern,froe,graevling,ukendt")]          // Unknown
    [InlineData("odder,egern,froe,graevling, ")]               // Blank
    public async Task HandleAsync_InvalidKeys_PreservesSelectionAndDoesNotSave(string input)
    {
        var originalSelection = _catalog.Select(avatar => avatar.IsActive).ToArray();

        await Assert.ThrowsAsync<ValidationException>(() =>
            _handler.HandleAsync(input.Split(','), CancellationToken.None));

        Assert.Equal(originalSelection, _catalog.Select(avatar => avatar.IsActive).ToArray());
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
