import {writeFileSync} from "node:fs"
// Each cell is a 2px square. Keep the point in the same place in all states.
const shape=[
"##",
"#W#",
"#WW#",
"#WAL#",
"#WAAL#",
"#WLABL#",
"#WLABBL#",
"#WLAASSL#",
"#WABL####",
"#L##AB#",
"##.#LS#",
"....##"
]
const palettes=[
["101523","ffffff","e3f7fa","b9e3ed","7db4ce","456080"],
["0b1724","ffffff","adfff5","55ebde","1cbaca","126482"],
["22162a","fff7ce","ffdc80","ffa338","ec6828","983827"]
]
for(const [state,palette] of palettes.entries()){
  const b=Buffer.alloc(4222)
  const word=(i,v)=>b.writeUInt16LE(v,i),dw=(i,v)=>b.writeUInt32LE(v,i)
  word(2,2);word(4,1);b[6]=b[7]=32;word(10,0);word(12,0)
  dw(14,b.length-22);dw(18,22);dw(22,40);dw(26,32);dw(30,64);word(34,1);word(36,32);dw(42,4096)
  for(let y=0;y<32;y++)for(let x=0;x<32;x++){
    const row=31-y
    const c=shape[y>>1]?.[x>>1]??'.'
    const color=palette['#WLABS'.indexOf(c)]
    if(!color)b[4158+row*4+(x>>3)]|=128>>(x%8)
    else dw(62+4*(row*32+x),parseInt('ff'+color,16))
  }
  writeFileSync(new URL('../src/Launcher/Assets/'+['Rift','Hover','Press'][state]+'.cur',import.meta.url),b)
}
