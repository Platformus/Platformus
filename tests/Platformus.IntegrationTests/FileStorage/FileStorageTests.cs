// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using DirectoryNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.DirectoryNotFoundException;
using FileNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.FileNotFoundException;

namespace Platformus.IntegrationTests.FileStorage;

/// <summary>
/// Behavior of a file storage that is the same for all the implementations, so the file manager works with any of them.
/// Each test works in its own root (a directory or a prefix of the keys), which is deleted after it.
/// </summary>
public abstract class FileStorageTests : IAsyncDisposable
{
  private readonly string rootPath = $"platformus-tests-{Guid.NewGuid():N}";
  private IFileStorage? fileStorage;

  /// <summary>
  /// File storage of the test, created when it's used first (so a test of an unconfigured storage is skipped).
  /// </summary>
  protected IFileStorage FileStorage => this.fileStorage ??= this.CreateFileStorage(this.rootPath);

  /// <summary>
  /// Whether an empty directory exists in the storage. The object storages have no directories, they exist there
  /// while they have files.
  /// </summary>
  protected virtual bool KeepsEmptyDirectories => true;

  private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

  [Fact]
  public async Task File_WrittenAndRead_KeepsContentAndIsDeleted()
  {
    IFileProxy fileProxy = this.FileStorage.CreateFileProxy("tours/mars", "itinerary.txt");

    Assert.False(await fileProxy.ExistsAsync(CancellationToken));
    Assert.Null(await fileProxy.GetLastModifiedAsync(CancellationToken));

    await fileProxy.WriteTextAsync("Day 1: landing. Day 2: dust storm.", CancellationToken);

    Assert.True(await fileProxy.ExistsAsync(CancellationToken));
    Assert.Equal("Day 1: landing. Day 2: dust storm.", await fileProxy.ReadTextAsync(CancellationToken));
    Assert.Equal("Day 1: landing. Day 2: dust storm."u8.ToArray(), await fileProxy.ReadBytesAsync(CancellationToken));
    Assert.InRange(await fileProxy.GetLastModifiedAsync(CancellationToken) ?? DateTime.MinValue, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(5));

    await fileProxy.WriteBytesAsync("Day 1: landing. Day 2: dust storm. Day 3: more dust."u8.ToArray(), CancellationToken);

    Assert.Equal("Day 1: landing. Day 2: dust storm. Day 3: more dust.", await fileProxy.ReadTextAsync(CancellationToken));

    await fileProxy.DeleteAsync(CancellationToken);

    Assert.False(await fileProxy.ExistsAsync(CancellationToken));
    await Assert.ThrowsAsync<FileNotFoundException>(() => fileProxy.DeleteAsync(CancellationToken));
    await Assert.ThrowsAsync<FileNotFoundException>(() => fileProxy.ReadStreamAsync(CancellationToken));
    await Assert.ThrowsAsync<FileNotFoundException>(() => fileProxy.ReadBytesAsync(CancellationToken));
  }

  [Fact]
  public async Task WriteStream_FromPositionOrUnseekable_WritesRestOfStream()
  {
    IFileProxy fileProxy = this.FileStorage.CreateFileProxy("/tickets/moon.txt");

    using (MemoryStream stream = new MemoryStream("Draft. Moon, one way"u8.ToArray()))
    {
      stream.Position = 7;
      await fileProxy.WriteStreamAsync(stream, CancellationToken);
    }

    Assert.Equal("Moon, one way", await fileProxy.ReadTextAsync(CancellationToken));

    // The passenger has changed their mind.
    using (Stream stream = new UnseekableStream("Moon, round trip"u8.ToArray()))
      await fileProxy.WriteStreamAsync(stream, CancellationToken);

    Assert.Equal("Moon, round trip", await fileProxy.ReadTextAsync(CancellationToken));
  }

  [Fact]
  public async Task ReadStream_Seeks_ReadsFromPosition()
  {
    byte[] content = Enumerable.Range(0, 1000).Select(i => (byte)(i % 256)).ToArray();
    IFileProxy fileProxy = this.FileStorage.CreateFileProxy("launches", "telemetry.bin");

    await fileProxy.WriteBytesAsync(content, CancellationToken);

    using Stream stream = await fileProxy.ReadStreamAsync(CancellationToken);
    byte[] buffer = new byte[10];

    Assert.True(stream.CanSeek);
    Assert.Equal(1000, stream.Length);

    stream.Seek(500, SeekOrigin.Begin);
    await stream.ReadExactlyAsync(buffer, CancellationToken);

    Assert.Equal(content[500..510], buffer);
    Assert.Equal(510, stream.Position);

    stream.Position = 990;
    await stream.ReadExactlyAsync(buffer, CancellationToken);

    Assert.Equal(content[990..], buffer);
    Assert.Equal(0, await stream.ReadAsync(buffer, CancellationToken));
  }

  [Fact]
  public async Task EmptyFile_IsWrittenAndRead()
  {
    // No complaints so far.
    IFileProxy fileProxy = this.FileStorage.CreateFileProxy("feedback", "complaints.txt");

    await fileProxy.WriteBytesAsync([], CancellationToken);

    Assert.True(await fileProxy.ExistsAsync(CancellationToken));
    Assert.Empty(await fileProxy.ReadBytesAsync(CancellationToken));
    Assert.Equal(string.Empty, await fileProxy.ReadTextAsync(CancellationToken));
  }

  [Fact]
  public async Task File_Moved_IsAtDestinationOnly()
  {
    IFileProxy fileProxy = this.FileStorage.CreateFileProxy("waitlist", "seat-request.txt");
    IFileProxy otherFileProxy = this.FileStorage.CreateFileProxy("seats", "1a.txt");

    await fileProxy.WriteTextAsync("Window seat, please", CancellationToken);
    await otherFileProxy.WriteTextAsync("Reserved for the captain", CancellationToken);
    await fileProxy.MoveAsync("seats/economy", "2b.txt", CancellationToken);

    IFileProxy movedFileProxy = this.FileStorage.CreateFileProxy("seats/economy", "2b.txt");

    Assert.False(await fileProxy.ExistsAsync(CancellationToken));
    Assert.Equal("Window seat, please", await movedFileProxy.ReadTextAsync(CancellationToken));
    await Assert.ThrowsAsync<FileNotFoundException>(() => fileProxy.MoveAsync("seats/economy", "2c.txt", CancellationToken));

    // The existing file isn't replaced: the captain keeps the seat.
    await Assert.ThrowsAnyAsync<FileStorageException>(() => movedFileProxy.MoveAsync("seats", "1a.txt", CancellationToken));
    Assert.Equal("Reserved for the captain", await otherFileProxy.ReadTextAsync(CancellationToken));
    Assert.True(await movedFileProxy.ExistsAsync(CancellationToken));
  }

  [Fact]
  public async Task Directory_WithContent_IsListed()
  {
    IDirectoryProxy directoryProxy = this.FileStorage.CreateDirectoryProxy("tours");

    Assert.False(await directoryProxy.ExistsAsync(CancellationToken));
    await Assert.ThrowsAsync<DirectoryNotFoundException>(() => directoryProxy.GetFileProxiesAsync(CancellationToken));
    await Assert.ThrowsAsync<DirectoryNotFoundException>(() => directoryProxy.GetDirectoryProxiesAsync(CancellationToken));

    await directoryProxy.CreateAsync(CancellationToken);
    await this.FileStorage.CreateFileProxy("tours", "brochure.txt").WriteTextAsync("Seven planets, no refunds", CancellationToken);
    await this.FileStorage.CreateFileProxy("tours/mars", "itinerary.txt").WriteTextAsync("Day 1: landing", CancellationToken);
    await this.FileStorage.CreateFileProxy("tours/venus", "itinerary.txt").WriteTextAsync("Day 1: sauna", CancellationToken);

    IFileProxy listedFileProxy = Assert.Single(await directoryProxy.GetFileProxiesAsync(CancellationToken));

    Assert.True(await directoryProxy.ExistsAsync(CancellationToken));
    Assert.Equal("tours", listedFileProxy.RelativePath);
    Assert.Equal("brochure.txt", listedFileProxy.Filename);
    Assert.Equal(25, listedFileProxy.Size);
    Assert.Equal(["tours/mars", "tours/venus"], (await directoryProxy.GetDirectoryProxiesAsync(CancellationToken)).Select(d => Normalize(d.RelativePath)).Order(StringComparer.Ordinal));
    Assert.Equal(["tours"], (await this.FileStorage.CreateDirectoryProxy(string.Empty).GetDirectoryProxiesAsync(CancellationToken)).Select(d => d.RelativePath));
  }

  [Fact]
  public async Task Directory_Created_IsKeptWhenEmpty()
  {
    Assert.SkipUnless(this.KeepsEmptyDirectories, "The storage has no directories, they exist while they have files.");

    IDirectoryProxy directoryProxy = this.FileStorage.CreateDirectoryProxy("hangar");
    IFileProxy fileProxy = this.FileStorage.CreateFileProxy("hangar", "rocket.txt");

    await directoryProxy.CreateAsync(CancellationToken);
    await directoryProxy.CreateAsync(CancellationToken);

    Assert.True(await directoryProxy.ExistsAsync(CancellationToken));
    Assert.Empty(await directoryProxy.GetFileProxiesAsync(CancellationToken));
    Assert.Empty(await directoryProxy.GetDirectoryProxiesAsync(CancellationToken));

    // The rocket has launched, the hangar stays.
    await fileProxy.WriteTextAsync("Fueled and ready", CancellationToken);
    await fileProxy.DeleteAsync(CancellationToken);

    Assert.True(await directoryProxy.ExistsAsync(CancellationToken));

    await directoryProxy.DeleteAsync(recursive: false, CancellationToken);

    Assert.False(await directoryProxy.ExistsAsync(CancellationToken));
  }

  [Fact]
  public async Task Directory_OfWrittenFile_Exists()
  {
    await this.FileStorage.CreateFileProxy("spaceports/cape", "gate-7.txt").WriteTextAsync("Boarding at T-minus 30", CancellationToken);

    Assert.True(await this.FileStorage.CreateDirectoryProxy("spaceports").ExistsAsync(CancellationToken));
    Assert.True(await this.FileStorage.CreateDirectoryProxy("spaceports/cape").ExistsAsync(CancellationToken));
    Assert.False(await this.FileStorage.CreateDirectoryProxy("spaceports/atlantis").ExistsAsync(CancellationToken));

    // A file isn't a directory, and a directory isn't a file.
    Assert.False(await this.FileStorage.CreateDirectoryProxy("spaceports/cape/gate-7.txt").ExistsAsync(CancellationToken));
    Assert.False(await this.FileStorage.CreateFileProxy("spaceports", "cape").ExistsAsync(CancellationToken));
  }

  [Fact]
  public async Task Directory_Deleted_RequiresRecursiveIfNotEmpty()
  {
    IDirectoryProxy directoryProxy = this.FileStorage.CreateDirectoryProxy("luggage");

    await directoryProxy.CreateAsync(CancellationToken);
    await this.FileStorage.CreateFileProxy("luggage/lost", "suitcase.txt").WriteTextAsync("Last seen near Saturn", CancellationToken);

    await Assert.ThrowsAnyAsync<FileStorageException>(() => directoryProxy.DeleteAsync(recursive: false, CancellationToken));
    Assert.True(await this.FileStorage.CreateFileProxy("luggage/lost", "suitcase.txt").ExistsAsync(CancellationToken));

    await directoryProxy.DeleteAsync(recursive: true, CancellationToken);

    Assert.False(await directoryProxy.ExistsAsync(CancellationToken));
    Assert.False(await this.FileStorage.CreateFileProxy("luggage/lost", "suitcase.txt").ExistsAsync(CancellationToken));
    await Assert.ThrowsAsync<DirectoryNotFoundException>(() => directoryProxy.DeleteAsync(recursive: true, CancellationToken));
  }

  [Fact]
  public async Task Directory_Moved_KeepsContent()
  {
    IDirectoryProxy directoryProxy = this.FileStorage.CreateDirectoryProxy("tours/asteroids");

    await directoryProxy.CreateAsync(CancellationToken);
    await this.FileStorage.CreateFileProxy("tours/asteroids", "brochure.txt").WriteTextAsync("Rocky, but cheap", CancellationToken);
    await this.FileStorage.CreateFileProxy("tours/asteroids/ceres", "itinerary.txt").WriteTextAsync("Day 1: mining tour", CancellationToken);
    await this.FileStorage.CreateFileProxy("tours/comets", "brochure.txt").WriteTextAsync("Long tails, long waits", CancellationToken);

    await Assert.ThrowsAnyAsync<FileStorageException>(() => directoryProxy.MoveAsync("tours/comets", CancellationToken));
    await Assert.ThrowsAnyAsync<FileStorageException>(() => directoryProxy.MoveAsync("tours/asteroids/ceres/inner", CancellationToken));

    await directoryProxy.MoveAsync("tours/cancelled", CancellationToken);

    Assert.False(await directoryProxy.ExistsAsync(CancellationToken));
    Assert.Equal("Rocky, but cheap", await this.FileStorage.CreateFileProxy("tours/cancelled", "brochure.txt").ReadTextAsync(CancellationToken));
    Assert.Equal("Day 1: mining tour", await this.FileStorage.CreateFileProxy("tours/cancelled/ceres", "itinerary.txt").ReadTextAsync(CancellationToken));
    Assert.Equal("Long tails, long waits", await this.FileStorage.CreateFileProxy("tours/comets", "brochure.txt").ReadTextAsync(CancellationToken));
    await Assert.ThrowsAsync<DirectoryNotFoundException>(() => directoryProxy.MoveAsync("tours/asteroids-2", CancellationToken));
  }

  [Theory]
  [InlineData("..", "evil.txt")]
  [InlineData("tours/../..", "evil.txt")]
  [InlineData("tours", "..")]
  [InlineData("tours", "mars/itinerary.txt")]
  [InlineData("tours", "mars\\itinerary.txt")]
  public void Proxy_PathOutsideStorage_Throws(string relativePath, string filename)
  {
    Assert.Throws<InvalidPathException>(() => this.FileStorage.CreateFileProxy(relativePath, filename));
  }

  /// <summary>
  /// Deletes the root of the test.
  /// </summary>
  public virtual async ValueTask DisposeAsync()
  {
    if (this.fileStorage != null)
    {
      try
      {
        await this.fileStorage.CreateDirectoryProxy(string.Empty).DeleteAsync(recursive: true, CancellationToken.None);
      }

      catch (DirectoryNotFoundException)
      {
      }
    }

    GC.SuppressFinalize(this);
  }

  /// <summary>
  /// Creates the storage with the root (a name of a directory or a prefix), or skips the test if the storage isn't
  /// configured.
  /// </summary>
  protected abstract IFileStorage CreateFileStorage(string rootPath);

  // The file system storage has the separators of the platform.
  private static string Normalize(string path)
  {
    return path.Replace('\\', '/');
  }

  // Stream that can't seek, as the one of a request body.
  private sealed class UnseekableStream : MemoryStream
  {
    public override bool CanSeek => false;
    public override long Length => throw new NotSupportedException();

    public override long Position
    {
      get => throw new NotSupportedException();
      set => throw new NotSupportedException();
    }

    public UnseekableStream(byte[] buffer) : base(buffer)
    {
    }

    public override long Seek(long offset, SeekOrigin loc)
    {
      throw new NotSupportedException();
    }
  }
}
