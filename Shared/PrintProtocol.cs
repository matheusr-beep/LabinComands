using System;
namespace LabComandos
{
 public sealed class PrintRequestMetadata
 {
  public string FileName { get; set; }
  public string Computer { get; set; }
  public string ClientId { get; set; }
  public string UserName { get; set; }
  public long Length { get; set; }
  public string Sha256 { get; set; }
 }
}
