package ir.hsuite.companion;

import com.google.zxing.BarcodeFormat;
import com.google.zxing.qrcode.QRCodeWriter;
import org.junit.Test;
import static org.junit.Assert.*;

public class QrPayloadDecoderTest {
    private static final String CODE = "HSUITE1|192.168.10.2|17484|"+"A".repeat(64)+"|"+"B".repeat(48);
    private static byte[] frame(String text,int width,int height) throws Exception {
        var bitmap = new QRCodeWriter().encode(text,BarcodeFormat.QR_CODE,width,height);
        byte[] image=new byte[width*height];
        for (int y=0;y<height;y++) for (int x=0;x<width;x++)
            image[y*width+x]=(byte)(bitmap.get(x,y)?0:255);
        return image;
    }
    @Test public void actualQrDecodes() throws Exception {
        assertEquals(CODE,QrPayloadDecoder.decode(frame(CODE,640,480),640,480));
    }
    @Test public void arbitraryQrAndMalformedPairingRejected() throws Exception {
        assertNull(QrPayloadDecoder.decode(frame("https://example.com",640,480),640,480));
        assertNull(QrPayloadDecoder.decode(frame(CODE.replace("192.168.10.2","8.8.8.8"),640,480),640,480));
        assertNull(QrPayloadDecoder.validate("x".repeat(257)));
    }
    @Test public void truncatedFramesRejected() {
        assertNull(QrPayloadDecoder.decode(new byte[8],640,480));
        assertNull(QrPayloadDecoder.decode(new byte[8],Integer.MAX_VALUE,4));
    }
    @Test public void rotatedQrDecodes() throws Exception {
        int n=512; byte[] input=frame(CODE,n,n),rotated=new byte[input.length];
        for(int y=0;y<n;y++) for(int x=0;x<n;x++) rotated[x*n+n-1-y]=input[y*n+x];
        assertEquals(CODE,QrPayloadDecoder.decode(rotated,n,n));
    }
}