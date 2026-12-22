const fs = require("fs"), assert=require('assert/strict'),vm=require('vm');
const js=fs.readFileSync("src/Check.js","utf8");
const names=['雙日聯票','船鳴套票','3/20單日票','3/21單日票'];
let n=0;
function test(expected,s,flag=''){
 const box={getClientRects:()=>[{}]};
 const rows=names.map((name,i)=>({...box,innerText:' 全區('+name+') '+(i===2?s:'已售完'),
   querySelector:()=>flag==='noLink'?null:{...box,closest:()=>flag==='disabled'}}));
 const area={...box,querySelectorAll:()=>rows};
 const ctx={location:{origin:'https://tixcraft.com',pathname:'/ticket/area/27_megaport/'+(flag==='other'?'111':'24353')},
  document:{body:{innerText:({limit:"We've Paused Access Due To High Activity On Your Network",blank:"  ",verify:"請完成人機驗證",queue:"You are now in the queue"})[flag]||'請選擇區域'},title:'選擇區域: 2027大港開唱X國泰世華銀行 | tixcraft拓元售票',querySelector:q=>q==='#selectseat'?(flag==='challenge'?null:area):{textContent:flag==='vip'?'優先購':'一般預售票專區'}},
  getComputedStyle:()=>({pointerEvents:'auto',visibility:'visible'})};
 assert.equal(vm.runInNewContext(js,ctx),expected);n++;
}
test('0,0,0,0','已售完','noLink');
test('0,0,2,0','剩餘 2 張'); test('0,0,+,0','熱賣中');
test('0,0,?,0','剩餘 0 張');test('0,0,?,0','熱賣中','noLink');
test('0,0,?,0','可購買','disabled');test('0,0,?,0','尚未開賣');
test('0,0,?,0','已售完 剩餘 1');test('unknown','有票','other');
test('unknown','有票','vip'); test('unknown','有票','challenge');
test('limited','熱賣中','limit');
test('blank','熱賣中','blank');
test('challenge','熱賣中','verify');
test('challenge','熱賣中','queue');
console.log(n+' ticket scenarios OK');
