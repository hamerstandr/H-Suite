package ir.hsuite.companion;

import com.google.zxing.BinaryBitmap;
import com.google.zxing.DecodeHintType;
import com.google.zxing.ReaderException;
import com.google.zxing.PlanarYUVLuminanceSource;
import com.google.zxing.common.HybridBinarizer;
import com.google.zxing.qrcode.QRCodeReader;
import java.util.Collections;

/** Pure decoder: accepts only the existing, authenticated H Suite pairing envelope. */
final class QrPayloadDecoder {
    static String decode(byte[] yuv, int width, int height) {
        if (width <= 0 || height <= 0 || width > 4096 || height > 4096 ||
                yuv == null || yuv.length < (long) width * height) return null;
        QRCodeReader reader = new QRCodeReader();
        try {
            var image = new PlanarYUVLuminanceSource(yuv,width,height,0,0,width,height,false);
            var result = reader.decode(new BinaryBitmap(new HybridBinarizer(image)),
                    Collections.singletonMap(DecodeHintType.TRY_HARDER, Boolean.TRUE));
            return validate(result.getText());
        } catch (ReaderException | IllegalArgumentException ignored) {
            return null;
        } finally {
            reader.reset();
        }
    }

    static String validate(String raw) {
        if (raw == null || raw.length() > 256) return null;
        try {
            Pairing.parse(raw);
            return raw.trim();
        } catch (IllegalArgumentException ignored) {
            return null;
        }
    }
}