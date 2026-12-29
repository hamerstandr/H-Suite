package ir.hsuite.companion;

import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.*;

final class LanDiscovery {
    static final int PORT=17485;
    static final String QUERY="HSUITE_DISCOVER_1";
    static String parse(String value,InetAddress source){
        String[] parts=value.split("\\|",-1);
        if(parts.length!=3||!parts[0].equals("HSUITE_FOUND_1")||!parts[2].equals("17484")||
           !Pairing.privateIp(parts[1])||!parts[1].equals(source.getHostAddress()))return null;
        return parts[1];
    }
    static final class Host {
        final String ip, pin;
        Host(String ip,String pin){this.ip=ip;this.pin=pin;}
    }
    static Host parseHost(String reply,InetAddress source){
        String[] parts=reply.split("\\|",-1);
        if(parts.length==4 && parts[0].equals("HSUITE_FOUND_2") && parts[2].equals("17484")
                && Pairing.privateIp(parts[1]) && parts[1].equals(source.getHostAddress())
                && parts[3].matches("[0-9A-F]{64}"))return new Host(parts[1],parts[3]);
        String legacy=parse(reply,source);
        return legacy==null?null:new Host(legacy,null);
    }
    static List<Host> find() throws Exception {
        Set<InetAddress> destinations=new LinkedHashSet<>();
        Enumeration<NetworkInterface> all=NetworkInterface.getNetworkInterfaces();
        while(all.hasMoreElements()){
            NetworkInterface n=all.nextElement();
            if(!n.isUp()||n.isLoopback())continue;
            for(InterfaceAddress a:n.getInterfaceAddresses()){
                if(a.getAddress() instanceof Inet4Address && Pairing.privateIp(a.getAddress().getHostAddress()) && a.getBroadcast()!=null)
                    destinations.add(a.getBroadcast());
            }
        }
        if(destinations.isEmpty())return Collections.emptyList();
        destinations.add(InetAddress.getByName("255.255.255.255"));
        Map<String,Host> found=new LinkedHashMap<>();

        try(DatagramSocket socket=new DatagramSocket()){
            socket.setBroadcast(true);
            for(String query:new String[]{"HSUITE_DISCOVER_2",QUERY}){
                byte[] send=query.getBytes(StandardCharsets.US_ASCII);
                for(InetAddress dest:destinations){
                    try{socket.send(new DatagramPacket(send,send.length,dest,PORT));}
                    catch(java.io.IOException ignored){}
                }
            }
            long end=System.nanoTime()+2_000_000_000L;
            while(found.size()<12){
                long remaining=(end-System.nanoTime())/1_000_000L;
                if(remaining<=0)break;
                socket.setSoTimeout((int)Math.max(1,remaining));
                byte[] bytes=new byte[128];DatagramPacket packet=new DatagramPacket(bytes,bytes.length);
                try{socket.receive(packet);}catch(SocketTimeoutException timeout){break;}
                if(packet.getPort()!=PORT)continue;
                Host candidate=parseHost(new String(bytes,0,packet.getLength(),StandardCharsets.US_ASCII),packet.getAddress());
                if(candidate!=null){
                    if(candidate.pin!=null)found.put(candidate.ip,candidate);
                    else found.putIfAbsent(candidate.ip,candidate);
                }
            }
        }
        return new ArrayList<>(found.values());
    }
}