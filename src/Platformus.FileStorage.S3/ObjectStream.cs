// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Amazon.S3;
using Amazon.S3.Model;

namespace Platformus.FileStorage.S3;

// Read-only stream of an object that can seek (the response of the service can't). The object is requested from the
// current position when the stream is read (and again after it seeks), so a range of the object is read without
// reading what's before it.
internal sealed class ObjectStream : Stream
{
  private readonly IAmazonS3 s3Client;
  private readonly string bucketName;
  private readonly string key;
  private readonly long length;
  private long position;

  // Response of the service from the current position, or null if it isn't requested yet.
  private GetObjectResponse? response;

  public override bool CanRead => true;
  public override bool CanSeek => true;
  public override bool CanWrite => false;
  public override long Length => this.length;

  public override long Position
  {
    get => this.position;
    set => this.Seek(value, SeekOrigin.Begin);
  }

  public ObjectStream(IAmazonS3 s3Client, string bucketName, string key, long length)
  {
    this.s3Client = s3Client;
    this.bucketName = bucketName;
    this.key = key;
    this.length = length;
  }

  public override int Read(byte[] buffer, int offset, int count)
  {
    return this.ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();
  }

  public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
  {
    return this.ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
  }

  public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
  {
    if (this.position >= this.length || buffer.Length == 0)
      return 0;

    this.response ??= await this.s3Client.GetObjectAsync(
      new GetObjectRequest { BucketName = this.bucketName, Key = this.key, ByteRange = new ByteRange(this.position, this.length - 1) },
      cancellationToken
    );

    int count = await this.response.ResponseStream.ReadAsync(buffer, cancellationToken);

    this.position += count;
    return count;
  }

  public override long Seek(long offset, SeekOrigin origin)
  {
    long newPosition = origin switch {
      SeekOrigin.Begin => offset,
      SeekOrigin.Current => this.position + offset,
      SeekOrigin.End => this.length + offset,
      _ => throw new ArgumentOutOfRangeException(nameof(origin))
    };

    ArgumentOutOfRangeException.ThrowIfNegative(newPosition, nameof(offset));

    // The current response can't be used from another position.
    if (newPosition != this.position)
    {
      this.response?.Dispose();
      this.response = null;
      this.position = newPosition;
    }

    return newPosition;
  }

  public override void Flush()
  {
  }

  public override void SetLength(long value)
  {
    throw new NotSupportedException();
  }

  public override void Write(byte[] buffer, int offset, int count)
  {
    throw new NotSupportedException();
  }

  protected override void Dispose(bool disposing)
  {
    if (disposing)
    {
      this.response?.Dispose();
      this.response = null;
    }

    base.Dispose(disposing);
  }
}
