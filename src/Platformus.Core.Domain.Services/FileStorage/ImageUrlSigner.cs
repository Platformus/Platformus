// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Signing;

namespace Platformus.Core.Domain.Services.FileStorage;

/// <summary>
/// Signs the URLs of the processed images (e.g. "/files/k3f9x2qa/photo.jpg?w=300&amp;h=200&amp;s=..."), so the delivery
/// processes any size or crop only by the URLs the server builds (e.g. the images of the site), while the other URLs
/// can request only the preset sizes (see <c>ImageOptions.Sizes</c>). Otherwise anyone could fill the cache of the
/// processed images and load the CPU with the endless combinations. A signature is the first 16 bytes of HMAC-SHA256 of
/// the ID of the file and the processing (see <see cref="Signer"/>), so it doesn't expire and the processed images
/// are cached by their URLs.
/// </summary>
public class ImageUrlSigner
{
  private const string Purpose = "images";
  private const int SignatureLength = 16;

  private readonly Signer signer;

  /// <summary>
  /// Creates the signer.
  /// </summary>
  public ImageUrlSigner(Signer signer)
  {
    this.signer = signer;
  }

  /// <summary>
  /// Returns the signature of the processing of the image (the value of the "s" parameter).
  /// </summary>
  /// <param name="fileId">ID of the file.</param>
  /// <param name="width">Width in pixels, or <c>null</c>.</param>
  /// <param name="height">Height in pixels, or <c>null</c>.</param>
  /// <param name="isContained">Whether the image fits inside both of the sizes (only if both are set).</param>
  /// <param name="crop">Area of the original image ("x,y,width,height"), or <c>null</c>.</param>
  /// <returns>Signature, or <c>null</c> without the server key (only the preset sizes are delivered then).</returns>
  public string? Sign(string fileId, int? width, int? height, bool isContained = false, string? crop = null)
  {
    return this.signer.CanSign ? this.signer.Sign(Purpose, GetData(fileId, width, height, isContained, crop), SignatureLength) : null;
  }

  /// <summary>
  /// Checks the signature of the processing of the image. There are no valid signatures without the server key.
  /// </summary>
  /// <param name="fileId">ID of the file.</param>
  /// <param name="width">Width in pixels, or <c>null</c>.</param>
  /// <param name="height">Height in pixels, or <c>null</c>.</param>
  /// <param name="isContained">Whether the image fits inside both of the sizes (only if both are set).</param>
  /// <param name="crop">Area of the original image ("x,y,width,height"), or <c>null</c>.</param>
  /// <param name="signature">Signature from the URL.</param>
  /// <returns>Whether the signature is valid.</returns>
  public bool IsValid(string fileId, int? width, int? height, bool isContained, string? crop, string? signature)
  {
    return this.signer.Verify(Purpose, GetData(fileId, width, height, isContained, crop), signature, SignatureLength);
  }

  // The fit is signed only if both of the sizes are set, as it doesn't matter otherwise (the same image is processed).
  private static string GetData(string fileId, int? width, int? height, bool isContained, string? crop)
  {
    string fit = width != null && height != null ? (isContained ? "contain" : "cover") : string.Empty;

    return FormattableString.Invariant($"{fileId}?w={width}&h={height}&fit={fit}&crop={crop}");
  }
}
