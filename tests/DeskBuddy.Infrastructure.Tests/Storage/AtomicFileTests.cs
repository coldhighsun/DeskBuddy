using System.Text;
using DeskBuddy.Infrastructure.Storage;

namespace DeskBuddy.Infrastructure.Tests.Storage;

/// <summary>
/// Tests for <see cref="AtomicFile"/>.
/// </summary>
public sealed class AtomicFileTests : IDisposable
{
    /// <summary>
    /// A directory of its own for each test.
    /// </summary>
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "DeskBuddyTests", Guid.NewGuid().ToString("N"));

    /// <inheritdoc />
    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    /// <summary>
    /// Writing creates the missing directory, stores the text as UTF-8 without a byte order mark and leaves no temporary
    /// file behind.
    /// </summary>
    [Fact]
    public async Task WriteAllTextAsync_NewFileInMissingDirectory_WritesPlainUtf8()
    {
        // Arrange
        var path = Path.Combine(_directory, "sub", "settings.json");

        // Act
        await AtomicFile.WriteAllTextAsync(path, "{\"name\":\"宠物\"}", TestContext.Current.CancellationToken);

        // Assert
        var bytes = await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken);
        bytes.Take(3).Should().NotEqual(Encoding.UTF8.GetPreamble());
        Encoding.UTF8.GetString(bytes).Should().Be("{\"name\":\"宠物\"}");
        File.Exists(path + ".tmp").Should().BeFalse();
    }

    /// <summary>
    /// Writing over an existing file replaces its whole content.
    /// </summary>
    [Fact]
    public async Task WriteAllTextAsync_ExistingFile_ReplacesContent()
    {
        // Arrange
        var path = Path.Combine(_directory, "settings.json");
        await AtomicFile.WriteAllTextAsync(path, "a much longer first version", TestContext.Current.CancellationToken);

        // Act
        await AtomicFile.WriteAllTextAsync(path, "short", TestContext.Current.CancellationToken);

        // Assert
        (await AtomicFile.ReadAllTextAsync(path, TestContext.Current.CancellationToken)).Should().Be("short");
    }

    /// <summary>
    /// A file that another process has open for a moment is read once it is let go.
    /// </summary>
    [Fact]
    public async Task ReadAllTextAsync_FileLockedBriefly_RetriesUntilReleased()
    {
        // Arrange
        var path = Path.Combine(_directory, "settings.json");
        await AtomicFile.WriteAllTextAsync(path, "content", TestContext.Current.CancellationToken);
        var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        var release = Task.Run(
            async () =>
            {
                await Task.Delay(TimeSpan.FromMilliseconds(150), TestContext.Current.CancellationToken);
                await locked.DisposeAsync();
            },
            TestContext.Current.CancellationToken);

        // Act
        var text = await AtomicFile.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
        await release;

        // Assert
        text.Should().Be("content");
    }

    /// <summary>
    /// A lock that outlasts the attempts is reported to the caller rather than swallowed.
    /// </summary>
    [Fact]
    public async Task ReadAllTextAsync_FileStaysLocked_ThrowsIoException()
    {
        // Arrange
        var path = Path.Combine(_directory, "settings.json");
        await AtomicFile.WriteAllTextAsync(path, "content", TestContext.Current.CancellationToken);
        await using var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);

        // Act
        var read = () => AtomicFile.ReadAllTextAsync(path, TestContext.Current.CancellationToken);

        // Assert
        await read.Should().ThrowAsync<IOException>();
    }

    /// <summary>
    /// Cancelling while the file is locked ends the wait instead of using up the attempts.
    /// </summary>
    [Fact]
    public async Task ReadAllTextAsync_CancelledWhileLocked_ThrowsOperationCanceled()
    {
        // Arrange
        var path = Path.Combine(_directory, "settings.json");
        await AtomicFile.WriteAllTextAsync(path, "content", TestContext.Current.CancellationToken);
        await using var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancellation.CancelAfter(TimeSpan.FromMilliseconds(50));

        // Act
        var read = () => AtomicFile.ReadAllTextAsync(path, cancellation.Token);

        // Assert
        await read.Should().ThrowAsync<OperationCanceledException>();
    }

    /// <summary>
    /// A failure that is not about the file being in use is thrown at once and not tried again.
    /// </summary>
    [Fact]
    public async Task ReadAllTextAsync_FileMissing_ThrowsWithoutRetrying()
    {
        // Arrange
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "missing.json");
        var startedAt = DateTimeOffset.UtcNow;

        // Act
        var read = () => AtomicFile.ReadAllTextAsync(path, TestContext.Current.CancellationToken);

        // Assert: four pauses of 100 ms would have been needed to give up after retrying.
        await read.Should().ThrowAsync<FileNotFoundException>();
        (DateTimeOffset.UtcNow - startedAt).Should().BeLessThan(TimeSpan.FromMilliseconds(300));
    }
}
