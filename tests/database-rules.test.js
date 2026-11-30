// Firebase Realtime Database kurallarını emülatörde dener (Node 18+, Java 11+).
// Çalıştırma (repo kökünden):
//   npx firebase-tools emulators:exec --only database --project demo-belowhell "node tests/database-rules.test.js"
const NS = 'demo-belowhell-default-rtdb';
const base = 'http://127.0.0.1:9055';
const b64 = o => Buffer.from(JSON.stringify(o)).toString('base64url');
const tok = uid => b64({alg:'none',typ:'JWT'}) + '.' + b64({sub:uid,user_id:uid,aud:'demo-belowhell',iss:'https://securetoken.google.com/demo-belowhell',iat:Math.floor(Date.now()/1000),exp:Math.floor(Date.now()/1000)+3600,firebase:{sign_in_provider:'password'}}) + '.';
let fails = 0;
async function op(desc, expectOk, uid, method, path, body) {
  const r = await fetch(`${base}/${path}.json?ns=${NS}&auth=${tok(uid)}`, {method, body: body===undefined?undefined:JSON.stringify(body)});
  const ok = r.status === 200;
  const pass = ok === expectOk;
  if (!pass) fails++;
  console.log(`${pass?'OK  ':'FAIL'} ${expectOk?'izin ':'ret  '} ${desc} -> ${r.status}${pass?'':' '+(await r.text()).slice(0,120)}`);
}
(async () => {
  const user = {username:'alice',userID:'u1',registrationDate:'29.11.2026 23:10:00',isOnline:true,isAdmin:false,profileImage:'',highscore:0,kill:0,first:0,coin:0,level:1,friends:[],inventory:[],gender:'Non-binary',tribe:'',selectedCharacterSkin:0,characterSkins:[]};
  const U = 'Users/u1';
  console.log('-- oyunun meşru yazmaları');
  await op('kayıt: tüm kullanıcı JSON', true, 'u1', 'PUT', U, user);
  await op('kullanıcı adı rezervasyonu', true, 'u1', 'PUT', 'Usernames/alice', 'u1');
  await op('coin harcama sonrası toplam', true, 'u1', 'PUT', U+'/coin', 120);
  await op('highscore artışı', true, 'u1', 'PUT', U+'/highscore', 5);
  await op('kill artışı', true, 'u1', 'PUT', U+'/kill', 7);
  await op('first +1', true, 'u1', 'PUT', U+'/first', 1);
  await op('skin satın alma', true, 'u1', 'PUT', U+'/characterSkins', [5,7]);
  await op('skin seçme', true, 'u1', 'PUT', U+'/selectedCharacterSkin', 7);
  await op('kabile seçme', true, 'u1', 'PUT', U+'/tribe', 'Wolves');
  await op('cinsiyet', true, 'u1', 'PUT', U+'/gender', 'Female');
  await op('profil resmi (küçük)', true, 'u1', 'PUT', U+'/profileImage', 'A'.repeat(50000));
  await op('envanter', true, 'u1', 'PUT', U+'/inventory', {Sword:2, 'Health Potion':1});
  await op('envanter boşaltma', true, 'u1', 'DELETE', U+'/inventory');
  await op('arkadaş ekleme', true, 'u1', 'PUT', U+'/friends', ['u2']);
  await op('çevrimiçi', true, 'u1', 'PUT', U+'/isOnline', false);
  await op('lastSeen', true, 'u1', 'PUT', U+'/lastSeen', 1764457800);
  await op('aynı highscore tekrar', true, 'u1', 'PUT', U+'/highscore', 5);
  console.log('-- hile / bozma denemeleri');
  await op('highscore düşürme', false, 'u1', 'PUT', U+'/highscore', 3);
  await op('highscore absürt', false, 'u1', 'PUT', U+'/highscore', 2000000);
  await op('first +4', false, 'u1', 'PUT', U+'/first', 5);
  await op('level değiştirme', false, 'u1', 'PUT', U+'/level', 50);
  await op('admin olma', false, 'u1', 'PUT', U+'/isAdmin', true);
  await op('kullanıcı adı değiştirme', false, 'u1', 'PUT', U+'/username', 'bob');
  await op('tanımsız alan', false, 'u1', 'PUT', U+'/hack', 'x');
  await op('negatif coin', false, 'u1', 'PUT', U+'/coin', -5);
  await op('kesirli coin', false, 'u1', 'PUT', U+'/coin', 1.5);
  await op('kabile değiştirme', false, 'u1', 'PUT', U+'/tribe', 'Bears');
  await op('dev profil resmi', false, 'u1', 'PUT', U+'/profileImage', 'A'.repeat(2000001));
  await op('geçersiz skin', false, 'u1', 'PUT', U+'/characterSkins', [3]);
  await op('başkasının verisi', false, 'u1', 'PUT', 'Users/u2/coin', 999);
  await op('başkasının kullanıcı adı', false, 'u2', 'PUT', 'Usernames/alice', 'u2');
  await op('level silip yeniden yazma', false, 'u1', 'PATCH', U, {level: 50});
  console.log(fails ? `\n${fails} test başarısız` : '\nTüm testler geçti');
  process.exit(fails ? 1 : 0);
})();
