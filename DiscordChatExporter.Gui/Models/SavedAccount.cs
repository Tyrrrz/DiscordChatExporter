using System;
using System.IO;
using System.Text.Json.Serialization;
using Avalonia.Media.Imaging;
using DiscordChatExporter.Gui.Services;

namespace DiscordChatExporter.Gui.Models;

public sealed class SavedAccount
{
    private Bitmap? _avatarBitmap;
    private bool _avatarBitmapLoaded;

    public required string Id { get; set; }

    public required string Username { get; set; }

    public string? DisplayName { get; set; }

    public bool IsBot { get; set; }

    public string? AvatarUrl { get; set; }

    public string? AvatarBase64 { get; set; }

    [JsonConverter(typeof(SettingsService.TokenEncryptionConverter))]
    public string? Token { get; set; }

    [JsonIgnore]
    public bool HasAvatar => AvatarBitmap is not null;

    [JsonIgnore]
    public string Label =>
        !string.IsNullOrWhiteSpace(DisplayName)
        && !string.Equals(DisplayName, Username, StringComparison.OrdinalIgnoreCase)
            ? $"{DisplayName} (@{Username})"
            : Username;

    [JsonIgnore]
    public Bitmap? AvatarBitmap
    {
        get
        {
            if (!_avatarBitmapLoaded)
            {
                _avatarBitmapLoaded = true;
                if (!string.IsNullOrWhiteSpace(AvatarBase64))
                {
                    try
                    {
                        var bytes = Convert.FromBase64String(AvatarBase64);
                        using var stream = new MemoryStream(bytes);
                        _avatarBitmap = new Bitmap(stream);
                    }
                    catch
                    {
                        _avatarBitmap = null;
                    }
                }
            }

            return _avatarBitmap;
        }
    }

    public void InvalidateAvatarBitmap()
    {
        _avatarBitmap?.Dispose();
        _avatarBitmap = null;
        _avatarBitmapLoaded = false;
    }
}
