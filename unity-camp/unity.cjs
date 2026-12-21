const fs=require('node:fs'),path=require('node:path'),{spawnSync,spawn}=require('node:child_process');
process.chdir(__dirname);
const editor=process.env.UNITY_EDITOR||'F:\\Unity\\6000.6.6f1\\Editor\\Unity.exe';
const action=process.argv[2];
if(!['open','build','check'].includes(action))throw Error('node unity.cjs check | build | open');
if(!fs.existsSync(editor))throw Error('Укажите путь к Unity.exe в UNITY_EDITOR');
const args=['-projectPath',__dirname];
if(action==='open'){
  spawn(editor,args,{detached:true,stdio:'ignore'}).unref();
}else{
  const log=path.resolve('pilot-'+action+'.log');
  console.log('Unity • '+action+' • '+log);
  const r=spawnSync(editor,[...args,'-accept-apiupdate','-batchmode','-nographics','-quit','-buildTarget','Win64','-executeMethod',action==='build'?'Pilot.Build':'Pilot.Check','-logFile',log],{windowsHide:true,timeout:900000});
  const data=fs.existsSync(log)?fs.readFileSync(log,'utf8'):'';
  if(r.status!==0||!data.includes('PILOT_'+action.toUpperCase()+'_OK')||(action==='build'&&!fs.existsSync('Build/Game.exe'))){
    console.error(r.error||'Закройте редактор этого проекта и проверьте лицензию Unity.',data.split('\n').filter(l=>/error|exception|failed|licen/i.test(l)).slice(-18).join('\n'),data.slice(-600));
    process.exit(1);
  }
  console.log(action==='build'?'Готово • Build/Game.exe':'Компиляция и сцена проверены');
}


