namespace Keepus;

public sealed class VaultEnvelope
{
	public int Version { get; set; } = 1;

	public string Kdf { get; set; } = "PBKDF2-SHA256";

	public int Iterations { get; set; } = 600000;

	public string Cipher { get; set; } = "AES-256-GCM";

	public string Salt { get; set; } = "";

	public string Iv { get; set; } = "";

	public string Tag { get; set; } = "";

	public string Ciphertext { get; set; } = "";
}
