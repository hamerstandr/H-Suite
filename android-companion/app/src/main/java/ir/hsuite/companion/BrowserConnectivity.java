package ir.hsuite.companion;

import android.content.Context;
import android.net.ConnectivityManager;
import android.net.Network;
import android.net.NetworkCapabilities;

/** Phone connectivity only; no pairing request, probe, DNS or remote service calls. */
final class BrowserConnectivity {
    private BrowserConnectivity(){}
    static BrowserAccessPolicy.PhoneNetwork state(Context context){
        try{
            ConnectivityManager manager=(ConnectivityManager)context.getSystemService(Context.CONNECTIVITY_SERVICE);
            if(manager==null)return BrowserAccessPolicy.PhoneNetwork.UNKNOWN;
            Network active=manager.getActiveNetwork();
            NetworkCapabilities caps=active==null?null:manager.getNetworkCapabilities(active);
            if(active!=null&&caps==null)return BrowserAccessPolicy.PhoneNetwork.UNKNOWN;return BrowserAccessPolicy.phoneNetwork(true,active!=null,caps!=null&&caps.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET));
        }catch(RuntimeException e){return BrowserAccessPolicy.PhoneNetwork.UNKNOWN;}
    }
}
