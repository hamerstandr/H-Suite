package ir.hsuite.companion;

import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;

import java.nio.charset.StandardCharsets;
import java.security.KeyPairGenerator;
import java.security.KeyStore;
import java.security.PrivateKey;
import java.security.Signature;
import java.util.Base64;

final class DeviceIdentity {
    private static final String ALIAS = "hsuite-nearby-device";
    private static final String KEYSTORE = "AndroidKeyStore";

    private final String publicKey;
    private final String signature;

    private DeviceIdentity(String publicKey, String signature) {
        this.publicKey = publicKey;
        this.signature = signature;
    }

    static synchronized DeviceIdentity prove(String pin, String challenge) throws Exception {
        KeyStore store = KeyStore.getInstance(KEYSTORE);
        store.load(null);
        if (!store.containsAlias(ALIAS)) {
            KeyPairGenerator generator = KeyPairGenerator.getInstance(KeyProperties.KEY_ALGORITHM_EC, KEYSTORE);
            generator.initialize(new KeyGenParameterSpec.Builder(ALIAS, KeyProperties.PURPOSE_SIGN)
                    .setAlgorithmParameterSpec(new java.security.spec.ECGenParameterSpec("secp256r1"))
                    .setDigests(KeyProperties.DIGEST_SHA256).build());
            generator.generateKeyPair();
        }
        Signature signer = Signature.getInstance("SHA256withECDSA");
        signer.initSign((PrivateKey) store.getKey(ALIAS, null));
        signer.update(("HSuite device v1|" + pin + "|" + challenge).getBytes(StandardCharsets.US_ASCII));
        Base64.Encoder encoder = Base64.getEncoder();
        return new DeviceIdentity(
                encoder.encodeToString(store.getCertificate(ALIAS).getPublicKey().getEncoded()),
                encoder.encodeToString(signer.sign()));
    }

    void addHeaders(javax.net.ssl.HttpsURLConnection connection) {
        connection.setRequestProperty("X-HSuite-Device", publicKey);
        connection.setRequestProperty("X-HSuite-Device-Proof", signature);
    }
}
