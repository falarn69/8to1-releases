import {writeFileSync} from "node:fs"
function harp(notes,seconds,file){
 const rate=44100,n=Math.ceil(rate*seconds),buf=Buffer.alloc(44+2*n);
 buf.write("RIFF");buf.writeUInt32LE(buf.length-8,4);buf.write("WAVEfmt ",8);buf.writeUInt32LE(16,16);
 buf.writeUInt16LE(1,20);buf.writeUInt16LE(1,22);buf.writeUInt32LE(rate,24);buf.writeUInt32LE(rate*2,28);
 buf.writeUInt16LE(2,32);buf.writeUInt16LE(16,34);buf.write("data",36);buf.writeUInt32LE(2*n,40);
 for(let i=0;i<n;i++){
 let t=i/rate,y=0;
 notes.forEach((f,j)=>{let u=t-.067*j;if(u<0)return;
 const phase=Math.PI*2*u*f;
 y+=(Math.sin(phase)+.28*Math.sin(phase*2.002)*Math.exp(-20*u)+.14*Math.sin(phase*3))*Math.min(1,u*190)*Math.exp(-12*u);
 });
 buf.writeInt16LE(Math.round(14700*y*Math.min(1,(n-i)/540)),44+i*2);
 }
 writeFileSync(file,buf);
}
harp([493.88],.255,'harp-nav.wav');
harp([392,493.88,739.99],.55,'harp-confirm.wav');
