using Oekolariet.Domain.Aggregates.Avatars;

namespace Oekolariet.Domain.Tests.Avatars;

public sealed class AvatarTests
{
    [Fact]
    public void CreateForCatalog_WithImage_StartsUnselectedWithoutAName()
    {
        var avatar = Avatar.CreateForCatalog("new-avatar", "/images/new.png");

        Assert.False(avatar.IsActive);
        Assert.False(avatar.IsDeleted);
        Assert.Equal(string.Empty, avatar.Name);
        Assert.Equal("/images/new.png", avatar.ImageUrl);
    }

    [Fact]
    public void SetSelected_AfterDeselecting_CanSelectTheAvatarAgain()
    {
        var avatar = Avatar.CreateForCatalog("new-avatar", "/images/new.png");

        avatar.SetSelected(true);
        Assert.True(avatar.IsActive);

        avatar.SetSelected(false);
        Assert.False(avatar.IsActive);
        Assert.False(avatar.IsDeleted);

        avatar.SetSelected(true);
        Assert.True(avatar.IsActive);
    }

    [Fact]
    public void RemoveFromCatalog_KeepsTheKeyAndImageForEarlierGames()
    {
        var avatar = Avatar.Create("odder", "Otto Odder", "/images/otto.png");

        avatar.RemoveFromCatalog();

        Assert.True(avatar.IsDeleted);
        Assert.False(avatar.IsActive);
        Assert.Equal("odder", avatar.Key);
        Assert.Equal("/images/otto.png", avatar.ImageUrl);

        Assert.Throws<InvalidOperationException>(() => avatar.SetSelected(true));
        Assert.False(avatar.IsActive);
    }
}
