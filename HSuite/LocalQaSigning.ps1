# Explicitly local QA signing only. Never adds a certificate to Trusted Root/Trusted Publishers.
function Assert-QASignatureStatus {
 [CmdletBinding()]
 param([Parameter(Mandatory)]$Signature,[Parameter(Mandatory)][string]$ExpectedThumbprint)
 if($Signature.Status.ToString() -notin @('Valid','NotTrusted','UnknownError')){
   throw "Local QA Authenticode integrity verification failed: $($Signature.Status)"
 }
 if(!$Signature.SignerCertificate -or $Signature.SignerCertificate.Thumbprint -ne $ExpectedThumbprint){
   throw 'Unexpected signer in Authenticode result'
 }
}

function Assert-LocalQaSignature {
 [CmdletBinding()]
 param([Parameter(Mandatory)][string]$File,
       [Parameter(Mandatory)][System.Security.Cryptography.X509Certificates.X509Certificate2]$Certificate,
       [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$ExpectedSha256)
 # Get-AuthenticodeSignature can legitimately report untrusted/self-issued status for a QA cert.
 # HashMismatch/NotSigned/other failures are never accepted.
 $File=(Resolve-Path -LiteralPath $File).Path
 $actual=(Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash
 if($actual -ne $ExpectedSha256){throw 'Local QA signed-file SHA-256 mismatch'}
 $signature=Get-AuthenticodeSignature -LiteralPath $File
 Assert-QASignatureStatus -Signature $signature -ExpectedThumbprint $Certificate.Thumbprint
 $embedded=[System.Security.Cryptography.X509Certificates.X509Certificate]::CreateFromSignedFile($File)
 try{
   if($embedded.GetCertHashString() -ne $Certificate.Thumbprint){throw 'Embedded Authenticode signer differs from generated QA certificate'}
 }finally{$embedded.Dispose()}
 # Confirm bytes did not change between authenticity inspection and return.
 if((Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash -ne $ExpectedSha256){throw 'Local QA signed-file SHA-256 changed during validation'}
 return [pscustomobject]@{Sha256=$actual;TrustStatus=$signature.Status.ToString();Thumbprint=$Certificate.Thumbprint}
}

function Set-LocalQaSignature {
 [CmdletBinding()]
 param([Parameter(Mandatory)][string]$File,[Parameter(Mandatory)][System.Security.Cryptography.X509Certificates.X509Certificate2]$Certificate)
 if($Certificate.Subject -ne 'CN=H Suite Local QA Test Only' -or $Certificate.Issuer -ne $Certificate.Subject -or !$Certificate.HasPrivateKey){
   throw 'Local QA fallback requires the newly generated self-issued QA signing certificate'
 }
 $File=(Resolve-Path -LiteralPath $File).Path
 $signed=Set-AuthenticodeSignature -LiteralPath $File -Certificate $Certificate -HashAlgorithm SHA256
 Assert-QASignatureStatus -Signature $signed -ExpectedThumbprint $Certificate.Thumbprint
 $hash=(Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash
 Assert-LocalQaSignature -File $File -Certificate $Certificate -ExpectedSha256 $hash
}
