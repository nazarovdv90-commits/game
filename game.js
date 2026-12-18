'use strict';
// FAR HORIZON: standalone playable prototype. Balance values are prototype settings.
const canvas=document.getElementById('world'),ctx=canvas.getContext('2d');
const $=id=>document.getElementById(id);
const N=24,TW=48,TH=24,DAY=60;
let grid=[],villagers=[],jobs=[],buildings=[],particles=[],state,selected=null,hover=null,zoom=1,pan={x:0,y:0},drag=null,last=0,toastTimer=0,modalAction=null,audioOn=false,audio;
const tools=[
 {id:'food',icon:'✿',name:'Gather food',sub:'Berries · + food',hint:'Select a berry bush to gather food.'},
 {id:'water',icon:'◉',name:'Fetch water',sub:'River · + water',hint:'Select a river tile to collect fresh water.'},
 {id:'wood',icon:'♠',name:'Gather wood',sub:'Trees · + wood',hint:'Select a tree to gather wood.'},
 {id:'stone',icon:'⬟',name:'Gather stone',sub:'Rocks · + stone',hint:'Select a stone deposit to gather stone.'},
 {id:'shelter',icon:'⌂',name:'Build shelter',sub:'4 wood · 2 stone',hint:'Choose an empty grass tile for a shelter.'},
 {id:'fire',icon:'♨',name:'Make a fire',sub:'3 wood · 2 stone',hint:'Choose an empty grass tile for a campfire.'}
];

// UI translations are kept in the standalone game as well as the web version.
let language = 'en', modalKind = 'welcome', currentNotice = '';
try { language = localStorage.getItem('far-horizon-language') === 'ru' ? 'ru' : 'en'; } catch (_) {}
const ru = {
 'THE CAMP <i> / </i> A SETTLEMENT STORY':'СТОЯНКА <i> / </i> ИСТОРИЯ ПОСЕЛЕНИЯ',
 'FOOD':'ЕДА','WATER':'ВОДА','WOOD':'ДЕРЕВО','STONE':'КАМЕНЬ','PEOPLE':'ЖИТЕЛИ','GAME SPEED':'СКОРОСТЬ ИГРЫ',
 'THE GREEN VALLEY':'ЗЕЛЁНАЯ ДОЛИНА','A NEW BEGINNING':'НОВОЕ НАЧАЛО','YOUR JOURNEY':'ВАШ ПУТЬ',
 'A place to call home':'Место, которое станет домом','Guide your people from a wandering band to a thriving camp.':'Помогите своему племени превратить стоянку в процветающее поселение.',
 'SETTLEMENT PROGRESS':'РАЗВИТИЕ ПОСЕЛЕНИЯ','THE COMMUNITY':'ОБЩИНА','Life in the camp':'Жизнь в лагере',
 'Your people choose their own work. Give them places to gather and build, and they will take it from there.':'Жители сами выбирают работу. Укажите, где собирать ресурсы и строить, а они позаботятся об остальном.',
 'AVAILABLE HANDS':'СВОБОДНЫЕ РУКИ','CAMP MORALE':'НАСТРОЕНИЕ ЛАГЕРЯ','SHAPE YOUR SETTLEMENT':'ОБУСТРОЙТЕ ПОСЕЛЕНИЕ','What shall we do?':'Чем займёмся?',
 'SELECT A GOAL <b>→</b> CHOOSE A LOCATION':'ВЫБЕРИТЕ ЗАДАЧУ <b>→</b> УКАЖИТЕ МЕСТО',
 '◈ &nbsp; YOUR PEOPLE WILL FIND THEIR OWN WAY':'◈ &nbsp; ЖИТЕЛИ САМИ ВЫБЕРУТ РАБОТУ','SCROLL TO ZOOM &nbsp; · &nbsp; DRAG TO PAN &nbsp; · &nbsp; ESC TO CANCEL':'КОЛЕСО — МАСШТАБ &nbsp; · &nbsp; ПЕРЕТАЩИТЕ КАРТУ &nbsp; · &nbsp; ESC — ОТМЕНА',
 'A PLAYABLE PROTOTYPE · BEST PLAYED ON DESKTOP':'ИГРОВОЙ ПРОТОТИП · ЛУЧШЕ ИГРАТЬ НА КОМПЬЮТЕРЕ',
 'Gather food':'Собирать еду','Berries · + food':'Ягоды · + еда','Select a berry bush to gather food.':'Выберите ягодный куст для сбора еды.',
 'Fetch water':'Набрать воду','River · + water':'Река · + вода','Select a river tile to collect fresh water.':'Выберите участок реки для сбора пресной воды.',
 'Gather wood':'Собирать дерево','Trees · + wood':'Деревья · + дерево','Select a tree to gather wood.':'Выберите дерево для сбора древесины.',
 'Gather stone':'Собирать камень','Rocks · + stone':'Камни · + камень','Select a stone deposit to gather stone.':'Выберите залежь камня для сбора.',
 'Build shelter':'Построить жильё','4 wood · 2 stone':'4 дерева · 2 камня','Choose an empty grass tile for a shelter.':'Выберите пустой участок травы для жилья.',
 'Make a fire':'Разжечь костёр','3 wood · 2 stone':'3 дерева · 2 камня','Choose an empty grass tile for a campfire.':'Выберите пустой участок травы для костра.',
 'Select a goal below, then choose a place in the world.':'Выберите задачу внизу, затем укажите место на карте.',
 'Choose a suitable empty grass tile.':'Выберите подходящий пустой участок травы.','Choose a suitable resource location.':'Выберите подходящий источник ресурсов.',
 'Not enough materials. Gather more wood and stone.':'Недостаточно материалов. Соберите больше дерева и камня.',
 'Construction planned. An inhabitant will take the task.':'Строительство запланировано. Житель возьмётся за работу.',
 'This location is already being worked.':'Это место уже разрабатывается.','Task created. Your people will take it from here.':'Задача создана. Жители сами за неё возьмутся.',
 'The campfire is lit. Your people are warmer.':'Костёр разожжён. Жителям стало теплее.','A shelter is ready for your community.':'Жильё для общины готово.',
 'A gathering site is depleted. Choose another location.':'Ресурсы на участке закончились. Выберите другое место.',
 'Food or water ran short. Your community is struggling.':'Еда или вода закончились. Общине приходится тяжело.',
 'Cold winds arrive, but your campfire keeps the community safe.':'Поднялся холодный ветер, но костёр согревает общину.',
 'Cold winds strike! A campfire would have protected the camp.':'Поднялся холодный ветер! Костёр защитил бы лагерь.',
 'The first days are behind you. Complete your camp to thrive.':'Первые дни позади. Обустройте лагерь для процветания.',
 'WELCOME TO THE GREEN VALLEY':'ДОБРО ПОЖАЛОВАТЬ В ЗЕЛЁНУЮ ДОЛИНУ','A new beginning.':'Новое начало.',
 'A small community has arrived at the edge of the wilderness. Help them build a home, find food and water, and face the challenges ahead.':'Небольшая община пришла на край диких земель. Помогите ей построить жильё, найти еду и воду и справиться с испытаниями.',
 'Choose a goal':'Выберите задачу','Pick an action from the bottom bar.':'Выберите действие на нижней панели.',
 'Choose a place':'Укажите место','Click a suitable location in the valley.':'Нажмите на подходящее место в долине.',
 'Let life unfold':'Наблюдайте за жизнью','Your people gather and build on their own.':'Жители сами собирают ресурсы и строят.',
 'BEGIN YOUR STORY':'НАЧАТЬ ИГРУ','A FIELD GUIDE':'РУКОВОДСТВО','Life in the camp.':'Жизнь в лагере.',
 'Select a goal, then click a matching place. Villagers work automatically and bring supplies back to camp. Every day each person needs 2 food and 2 water. Prepare a fire before the cold winds on day 4.':'Выберите задачу и подходящее место. Жители работают сами и приносят припасы в лагерь. Каждый день человеку нужны 2 единицы еды и 2 воды. Разожгите костёр до холодного ветра на 4-й день.',
 'Gather and deliver':'Собирайте и доставляйте','Mark berry bushes, river, trees and stones. Workers continue until resources run out.':'Отмечайте ягодные кусты, реку, деревья и камни. Жители работают, пока ресурсы не закончатся.',
 'Make a home':'Постройте дом','Build three shelters for ten people, and a campfire for warmth.':'Постройте три жилища для десяти человек и костёр для тепла.',
 'Survive and thrive':'Выживите и процветайте','Reach day 5 with enough shelter, fire, food and water. Three shortages can end the journey.':'Доживите до 5-го дня с достаточным жильём, костром, едой и водой. Три нехватки подряд могут закончить путешествие.',
 'RETURN TO THE VALLEY':'ВЕРНУТЬСЯ В ДОЛИНУ','YOUR COMMUNITY ENDURES':'ОБЩИНА ВЫЖИЛА','THE JOURNEY ENDS HERE':'ПУТЕШЕСТВИЕ ОКОНЧЕНО',
 'A place to call home.':'Место, которое стало домом.','The wilderness prevails.':'Дикая природа победила.',
 'Through patience and perseverance, your people have made a home in the valley. This is only the beginning of their story.':'Благодаря терпению и упорству жители обрели дом в долине. Это только начало их истории.',
 'The community could not withstand the hardships of the valley. Every journey is a chance to learn; gather early and prepare for the cold.':'Община не выдержала трудностей. Каждое путешествие учит: собирайте припасы заранее и готовьтесь к холоду.',
 'A thriving camp stands in the Green Valley.':'В Зелёной долине выросло поселение.','Your people will remember this place.':'Жители запомнят это место.',
 'START A NEW STORY':'НАЧАТЬ ЗАНОВО','Critical':'Критическое','Struggling':'Тяжёлое','Uncertain':'Тревожное','Hopeful':'Бодрое',
 'Morning':'Утро','Afternoon':'День','Evening':'Вечер','Night':'Ночь','RESUME':'ПРОДОЛЖИТЬ','PAUSE':'ПАУЗА',
 'Build a campfire':'Постройте костёр','See the beginning of day 5':'Доживите до начала 5-го дня','How to play':'Как играть'
};
function tr(text){return language === 'ru' ? (ru[text] || text) : text}
function translateHTML(html){if(language!=='ru')return html;return html.replace(/>([^<]+)</g,(match,text)=>'>'+tr(text) +'<')}
function staticLanguage(){
 document.querySelector('.brand small').innerHTML=tr('THE CAMP <i> / </i> A SETTLEMENT STORY');
 document.querySelectorAll('.resource small').forEach((e,i)=>e.textContent=tr(['FOOD','WATER','WOOD','STONE','PEOPLE'][i]));
 const set=(sel,text)=>{document.querySelector(sel).textContent=tr(text)};
 set('.speed-label','GAME SPEED');
 document.querySelector('.world-label').innerHTML='<span class="tiny-line"></span> '+tr('THE GREEN VALLEY')+' <span class="tiny-line"></span><small>'+tr('A NEW BEGINNING')+'</small>';
 document.querySelector('.objective .eyebrow').innerHTML=tr('YOUR JOURNEY')+' <span>01 / 01</span>';
 set('.objective h2','A place to call home');set('.objective p','Guide your people from a wandering band to a thriving camp.');set('.progress-head span','SETTLEMENT PROGRESS');
 set('.inspector .eyebrow','THE COMMUNITY');set('.inspector h3','Life in the camp');set('#inspectorText','Your people choose their own work. Give them places to gather and build, and they will take it from there.');
 document.querySelectorAll('.inspector-stat span').forEach((e,i)=>e.textContent=tr(['AVAILABLE HANDS','CAMP MORALE'][i]));
 set('.build-heading .eyebrow','SHAPE YOUR SETTLEMENT');set('.build-heading h3','What shall we do?');document.querySelector('.build-tip').innerHTML=tr('SELECT A GOAL <b>→</b> CHOOSE A LOCATION');
 document.querySelectorAll('.bottom-foot span').forEach((e,i)=>e.innerHTML=tr(['◈ &nbsp; YOUR PEOPLE WILL FIND THEIR OWN WAY','SCROLL TO ZOOM &nbsp; · &nbsp; DRAG TO PAN &nbsp; · &nbsp; ESC TO CANCEL'][i]));
 set('.modal-note','A PLAYABLE PROTOTYPE · BEST PLAYED ON DESKTOP');$('helpBtn').title=tr('How to play');document.documentElement.lang=language;
 $('language').value=language;$('modalLanguage').value=language;
}
function renderModal(){
 if(modalKind==='welcome'){
  $('modalEyebrow').textContent=tr('WELCOME TO THE GREEN VALLEY');$('modalTitle').textContent=tr('A new beginning.');$('modalText').textContent=tr('A small community has arrived at the edge of the wilderness. Help them build a home, find food and water, and face the challenges ahead.');
  $('modalDetails').innerHTML=translateHTML('<div><b>01</b><span><strong>Choose a goal</strong>Pick an action from the bottom bar.</span></div><div><b>02</b><span><strong>Choose a place</strong>Click a suitable location in the valley.</span></div><div><b>03</b><span><strong>Let life unfold</strong>Your people gather and build on their own.</span></div>');$('modalButton').innerHTML=tr('BEGIN YOUR STORY')+' <span>→</span>';
 }else if(modalKind==='help'){
  $('modalEyebrow').textContent=tr('A FIELD GUIDE');$('modalTitle').textContent=tr('Life in the camp.');$('modalText').textContent=tr('Select a goal, then click a matching place. Villagers work automatically and bring supplies back to camp. Every day each person needs 2 food and 2 water. Prepare a fire before the cold winds on day 4.');
  $('modalDetails').innerHTML=translateHTML('<div><b>✿</b><span><strong>Gather and deliver</strong>Mark berry bushes, river, trees and stones. Workers continue until resources run out.</span></div><div><b>⌂</b><span><strong>Make a home</strong>Build three shelters for ten people, and a campfire for warmth.</span></div><div><b>☼</b><span><strong>Survive and thrive</strong>Reach day 5 with enough shelter, fire, food and water. Three shortages can end the journey.</span></div>');$('modalButton').innerHTML=tr('RETURN TO THE VALLEY')+' <span>→</span>';
 }else{
  const win=state.won;$('modalEyebrow').textContent=tr(win?'YOUR COMMUNITY ENDURES':'THE JOURNEY ENDS HERE');$('modalTitle').textContent=tr(win?'A place to call home.':'The wilderness prevails.');
  $('modalText').textContent=tr(win?'Through patience and perseverance, your people have made a home in the valley. This is only the beginning of their story.':'The community could not withstand the hardships of the valley. Every journey is a chance to learn; gather early and prepare for the cold.');
  $('modalDetails').innerHTML=`<div><b>✳</b><span><strong>${language==='ru'?'День':'Day'} ${state.day} · ${state.people} ${language==='ru'?'жителей':'inhabitants'}</strong>${tr(win?'A thriving camp stands in the Green Valley.':'Your people will remember this place.')}</span></div>`;$('modalButton').innerHTML=tr('START A NEW STORY')+' <span>→</span>';
 }
}
function setLanguage(value){language=value==='ru'?'ru':'en';try{localStorage.setItem('far-horizon-language',language)}catch(_){}staticLanguage();updateTools();updateUI();updateHint();renderModal();if(currentNotice)$('toast').textContent=tr(currentNotice)}
function updateHint(){$('hint').textContent=tr(selected?tools.find(t=>t.id===selected).hint:'Select a goal below, then choose a place in the world.')}
const names=['Aru','Nima','Tala','Kiru','Ona','Maku','Suri','Ena','Boru','Ila'];
function rand(x,y,s=0){let n=Math.sin(x*127.1+y*311.7+s*74.7)*43758.5453;return n-Math.floor(n)}
function init(){
 state={food:20,water:20,wood:10,stone:10,day:1,time:0,people:10,health:3,speed:1,paused:true,ended:false,challenge:false,won:false}; selected=null;hover=null;jobs=[];buildings=[];particles=[];pan={x:0,y:0};zoom=1;
 grid=[];for(let y=0;y<N;y++){let row=[];for(let x=0;x<N;x++){
  let river=x<3+Math.floor(1.3*Math.sin(y*.43)); let r=rand(x,y),type='grass';
  if(river)type='water';else if((x<10&&y<9)||(x>17&&y>13)) {if(r<.58)type='tree';else if(r<.69)type='bush';else if(r<.76)type='rock'} else {if(r<.13)type='tree';else if(r<.23)type='bush';else if(r<.29)type='rock'}
  if(x>=10&&x<=15&&y>=10&&y<=15)type='grass';
  row.push({x,y,type,variant:rand(x,y,2),amount:type==='tree'?18:type==='bush'?16:type==='rock'?16:999,marked:false});
 }grid.push(row)}
 // Guaranteed accessible resources around the camp.
 [[9,10,'bush'],[10,9,'bush'],[8,13,'tree'],[16,12,'tree'],[14,9,'rock'],[17,14,'rock']].forEach(([x,y,t])=>{grid[y][x].type=t;grid[y][x].amount=18});
 villagers=names.map((name,i)=>({name,x:11+rand(i,2)*3,y:11+rand(i,4)*3,child:i>=8,job:null,phase:'idle',wait:rand(i,1)*2,skin:['#b98363','#ce9a73','#a77259','#d9ad83'][i%4],cloth:['#aa8b6b','#d0b694','#998c70','#b8a186'][i%4]}));
 modalKind='welcome';renderModal();$('modal').classList.remove('hidden');modalAction=()=>{state.paused=false;updateUI()};
 staticLanguage();updateHint();
 updateTools();updateUI();resize();
}
function updateTools(){ $('tools').innerHTML=tools.map((t,i)=>`<button class="tool ${selected===t.id?'selected':''}" data-tool="${t.id}"><span class="num">${i+1}</span><span class="tool-icon">${t.icon}</span><strong>${tr(t.name)}</strong><small>${tr(t.sub)}</small></button>`).join('');document.querySelectorAll('.tool').forEach(b=>b.onclick=()=>selectTool(b.dataset.tool));}
function selectTool(id){if(state.ended)return;selected=selected===id?null:id;updateTools();updateHint();canvas.style.cursor=selected?'crosshair':'grab'}
function notice(text){currentNotice=text;$('toast').textContent=tr(text);$('toast').classList.add('show');toastTimer=3.5;}
function resize(){let r=canvas.getBoundingClientRect(),d=window.devicePixelRatio||1;canvas.width=r.width*d;canvas.height=r.height*d;ctx.setTransform(d,0,0,d,0,0)}window.addEventListener('resize',resize);
function center(){return {x:canvas.clientWidth/2+pan.x,y:canvas.clientHeight*.45+pan.y}}
function project(x,y){let c=center();return {x:c.x+(x-y)*TW*.5*zoom,y:c.y+(x+y-N+1)*TH*.5*zoom}}
function unproject(px,py){let c=center(),a=(px-c.x)/(TW*.5*zoom),b=(py-c.y)/(TH*.5*zoom)+N-1;return {x:Math.round((a+b)/2),y:Math.round((b-a)/2)}}
function tileAt(p){return p.x>=0&&p.y>=0&&p.x<N&&p.y<N?grid[p.y][p.x]:null}
function pathDiamond(x,y,w,h,fill,stroke){ctx.beginPath();ctx.moveTo(x,y-h/2);ctx.lineTo(x+w/2,y);ctx.lineTo(x,y+h/2);ctx.lineTo(x-w/2,y);ctx.closePath();ctx.fillStyle=fill;ctx.fill();if(stroke){ctx.strokeStyle=stroke;ctx.lineWidth=.6*zoom;ctx.stroke()}}
function ellipse(x,y,rx,ry,c){ctx.beginPath();ctx.ellipse(x,y,rx,ry,0,0,Math.PI*2);ctx.fillStyle=c;ctx.fill()}
function poly(points,c){ctx.beginPath();ctx.moveTo(...points[0]);for(let i=1;i<points.length;i++)ctx.lineTo(...points[i]);ctx.closePath();ctx.fillStyle=c;ctx.fill()}
function drawTile(t){let p=project(t.x,t.y),z=zoom;let green=['#aacb9e','#b0d0a4','#a8c99b','#b5d2a8'][Math.floor(t.variant*4)];let water=['#81b7b1','#88bfb7','#8bbdb2'][Math.floor(t.variant*3)];pathDiamond(p.x,p.y,TW*z+1,TH*z+1,t.type==='water'?water:green,'#ffffff0c');if(t.type==='water'&&t.variant>.5){ctx.strokeStyle='#d2e9d355';ctx.lineWidth=1*z;ctx.beginPath();ctx.moveTo(p.x-7*z,p.y);ctx.lineTo(p.x+3*z,p.y-2*z);ctx.stroke()}else if(t.type==='grass'&&t.variant>.68){ctx.fillStyle='#89ad83';ctx.fillRect(p.x,p.y-2*z,1.5*z,3*z);ctx.fillRect(p.x+5*z,p.y,1*z,2*z)}}
function drawTree(t,p){let z=zoom,x=p.x,y=p.y,v=t.variant;ellipse(x+5*z,y+5*z,15*z,6*z,'#688e6a45');ctx.fillStyle='#806d4f';ctx.fillRect(x-2*z,y-18*z,4*z,20*z);if(v<.5){poly([[x-14*z,y-13*z],[x,y-51*z],[x+14*z,y-13*z]],'#648d69');poly([[x-12*z,y-22*z],[x,y-59*z],[x+12*z,y-22*z]],'#739f77');poly([[x,y-59*z],[x+12*z,y-22*z],[x,y-25*z]],'#5f8b68')}else{ellipse(x,y-29*z,14*z,17*z,'#6e9b70');ellipse(x-8*z,y-28*z,9*z,12*z,'#7ea979');ellipse(x+6*z,y-35*z,9*z,12*z,'#83ae7c');ellipse(x-3*z,y-39*z,7*z,8*z,'#90b98a')}}
function drawBush(t,p){let z=zoom,x=p.x,y=p.y;ellipse(x+3*z,y+4*z,12*z,5*z,'#6c8e6840');ellipse(x,y-3*z,10*z,7*z,'#759b70');ellipse(x-6*z,y-4*z,6*z,6*z,'#85ab7a');ellipse(x+6*z,y-5*z,6*z,7*z,'#83a977');for(let i=0;i<5;i++)ellipse(x+(-7+i*3)*z,y-(3+(i%2)*4)*z,1.8*z,1.8*z,'#bd7268')}
function drawRock(t,p){let z=zoom,x=p.x,y=p.y;ellipse(x+3*z,y+4*z,12*z,4*z,'#698b6a40');poly([[x-10*z,y+1*z],[x-6*z,y-7*z],[x+2*z,y-11*z],[x+10*z,y-5*z],[x+11*z,y+1*z],[x+1*z,y+5*z]],'#a5aaa0');poly([[x-6*z,y-7*z],[x+2*z,y-11*z],[x+10*z,y-5*z],[x+1*z,y-3*z]],'#c6c9b9')}
function drawBuilding(b){let p=project(b.x,b.y),z=zoom,x=p.x,y=p.y;ellipse(x+4*z,y+7*z,22*z,8*z,'#546b5144');if(b.type==='shelter'){// tent with hide panels
 poly([[x-20*z,y+1*z],[x-8*z,y-23*z],[x+11*z,y-22*z],[x+22*z,y+1*z],[x+4*z,y+10*z]],b.complete?'#b79b74':'#b7aa8e');poly([[x-20*z,y+1*z],[x-8*z,y-23*z],[x+4*z,y+10*z]],b.complete?'#d3bc92':'#d5ccb2');poly([[x-8*z,y-23*z],[x+11*z,y-22*z],[x+22*z,y+1*z],[x+4*z,y+10*z]],b.complete?'#ad916d':'#b9ae96');poly([[x-8*z,y-14*z],[x-2*z,y+4*z],[x-12*z,y+2*z]],'#554f41');ctx.strokeStyle='#695d49';ctx.lineWidth=2*z;ctx.beginPath();ctx.moveTo(x-20*z,y+2*z);ctx.lineTo(x-8*z,y-25*z);ctx.lineTo(x+5*z,y+10*z);ctx.stroke();
 }else{for(let i=0;i<7;i++){let a=i*Math.PI*2/7;ellipse(x+Math.cos(a)*10*z,y+Math.sin(a)*5*z,3*z,2*z,'#9da99b')}ctx.strokeStyle='#755a40';ctx.lineWidth=3*z;ctx.beginPath();ctx.moveTo(x-7*z,y+3*z);ctx.lineTo(x+7*z,y-3*z);ctx.moveTo(x-6*z,y-3*z);ctx.lineTo(x+6*z,y+3*z);ctx.stroke();if(b.complete){poly([[x-5*z,y],[x-3*z,y-10*z],[x,y-5*z],[x+3*z,y-15*z],[x+6*z,y],[x,y+2*z]],'#e8964f');poly([[x-2*z,y],[x,y-8*z],[x+3*z,y]],'#ffe1a0')}}if(!b.complete){ctx.fillStyle='#ffffffcc';ctx.fillRect(x-17*z,y-34*z,34*z,4*z);ctx.fillStyle='#b9995f';ctx.fillRect(x-17*z,y-34*z,34*z*b.progress,4*z)}}
function drawVillager(v){let p=project(v.x,v.y),z=zoom,x=p.x,y=p.y,scale=v.child?.75:1;ellipse(x+2*z,y+2*z,5*z,2.5*z,'#506e4f66');ctx.strokeStyle='#655e4b';ctx.lineWidth=1.8*z*scale;ctx.beginPath();ctx.moveTo(x-2*z,y-4*z);ctx.lineTo(x-3*z,y);ctx.moveTo(x+2*z,y-4*z);ctx.lineTo(x+3*z,y);ctx.stroke();ellipse(x,y-7*z*scale,4*z*scale,5*z*scale,v.cloth);ellipse(x,y-14*z*scale,3.5*z*scale,4*z*scale,v.skin);ellipse(x,y-17*z*scale,3.5*z*scale,2*z*scale,'#51483d');if(v.phase==='return'){ctx.fillStyle=v.job?.type==='water'?'#a9ced0':'#b6946e';ctx.fillRect(x+3*z,y-9*z,4*z,5*z)}}
function draw(){ctx.clearRect(0,0,canvas.clientWidth,canvas.clientHeight);ctx.fillStyle='#b8d3b1';ctx.fillRect(0,0,canvas.clientWidth,canvas.clientHeight);for(let s=0;s<2*N-1;s++)for(let y=0;y<N;y++){let x=s-y;if(x>=0&&x<N)drawTile(grid[y][x])}
 let items=[];for(let row of grid)for(let t of row)if(['tree','bush','rock'].includes(t.type))items.push({order:t.x+t.y,kind:'tile',item:t});for(let b of buildings)items.push({order:b.x+b.y+.1,kind:'building',item:b});for(let v of villagers)items.push({order:v.x+v.y+.2,kind:'villager',item:v});items.sort((a,b)=>a.order-b.order);for(let o of items){if(o.kind==='tile'){let p=project(o.item.x,o.item.y);if(o.item.type==='tree')drawTree(o.item,p);if(o.item.type==='bush')drawBush(o.item,p);if(o.item.type==='rock')drawRock(o.item,p);if(o.item.marked){ctx.strokeStyle='#f9f8d2';ctx.lineWidth=1.5*zoom;ctx.beginPath();ctx.ellipse(p.x,p.y,14*zoom,7*zoom,0,0,Math.PI*2);ctx.stroke()}}else if(o.kind==='building')drawBuilding(o.item);else drawVillager(o.item)}
 if(hover&&selected){let t=tileAt(hover);if(t){let p=project(t.x,t.y);pathDiamond(p.x,p.y,TW*zoom,TH*zoom,valid(t,selected)?'#f3f6d655':'#d4786855',valid(t,selected)?'#fff9dc':'#e9a89a')}}
 // Gentle day/night tint, kept light for readability.
 let night=state.time/DAY; if(night>.73||night<.08){ctx.fillStyle='rgba(42,65,78,.13)';ctx.fillRect(0,0,canvas.clientWidth,canvas.clientHeight)}
}
function valid(t,type){if(type==='shelter'||type==='fire')return t.type==='grass'&&!buildings.some(b=>b.x===t.x&&b.y===t.y);return t.type===({food:'bush',water:'water',wood:'tree',stone:'rock'}[type])}
function command(t){if(!selected||!t)return;if(!valid(t,selected)){notice(selected==='shelter'||selected==='fire'?'Choose a suitable empty grass tile.':'Choose a suitable resource location.');return}if(selected==='shelter'||selected==='fire'){
 let cost=selected==='shelter'?{wood:4,stone:2}:{wood:3,stone:2};if(state.wood<cost.wood||state.stone<cost.stone){notice('Not enough materials. Gather more wood and stone.');return}state.wood-=cost.wood;state.stone-=cost.stone;let b={type:selected,x:t.x,y:t.y,progress:0,complete:false};buildings.push(b);jobs.push({type:'build',x:t.x,y:t.y,building:b,assigned:false});notice('Construction planned. An inhabitant will take the task.');
 }else{if(jobs.some(j=>j.type===selected&&j.x===t.x&&j.y===t.y)){notice('This location is already being worked.');return}jobs.push({type:selected,x:t.x,y:t.y,assigned:false});t.marked=true;notice('Task created. Your people will take it from here.');}updateUI()}
function assign(v){let available=jobs.filter(j=>!j.assigned&&(j.type==='build'||j.type==='water'||tileAt(j)?.amount>0));if(v.child)available=available.filter(j=>j.type==='food');if(!available.length)return;let j=available.sort((a,b)=>Math.hypot(v.x-a.x,v.y-a.y)-Math.hypot(v.x-b.x,v.y-b.y))[0];j.assigned=true;v.job=j;v.phase='out';v.work=0}
function move(v,x,y,dt){let dx=x-v.x,dy=y-v.y,d=Math.hypot(dx,dy),speed=1.65;if(d<speed*dt){v.x=x;v.y=y;return true}v.x+=dx/d*speed*dt;v.y+=dy/d*speed*dt;return false}
function update(dt){if(state.paused||state.ended)return;dt*=state.speed;state.time+=dt;
 for(let v of villagers){if(!v.job){v.wait-=dt;if(v.wait<=0){assign(v);v.wait=1}continue}let j=v.job;if(v.phase==='out'){if(move(v,j.x,j.y,dt)){v.phase='work';v.work=0}}else if(v.phase==='work'){v.work+=dt;if(j.type==='build'){j.building.progress=Math.min(1,v.work/6);if(v.work>=6){j.building.complete=true;jobs=jobs.filter(a=>a!==j);v.job=null;v.phase='idle';v.wait=.5;notice(j.building.type==='fire'?'The campfire is lit. Your people are warmer.':'A shelter is ready for your community.');updateUI()}}else if(v.work>=2.5){v.phase='return'}}else if(v.phase==='return'){if(move(v,12.5,12.5,dt)){let t=tileAt(j),gain=j.type==='food'?6:j.type==='water'?8:5;state[j.type]+=gain;if(j.type!=='water')t.amount-=gain;if(j.type!=='water'&&t.amount<=0){t.type='grass';t.marked=false;jobs=jobs.filter(a=>a!==j);v.job=null;v.phase='idle';notice('A gathering site is depleted. Choose another location.')}else v.phase='out';updateUI()}}}
 if(state.time>=DAY){state.time-=DAY;endDay()}
 if(toastTimer>0){toastTimer-=dt/state.speed;if(toastTimer<=0)$('toast').classList.remove('show')}
 updateUI();}
function endDay(){let need=state.people*2,short=state.food<need||state.water<need;state.food=Math.max(0,state.food-need);state.water=Math.max(0,state.water-need);if(short){state.health--;notice('Food or water ran short. Your community is struggling.')}else if(state.health<3)state.health++;state.day++;
 if(state.day===4&&!state.challenge){state.challenge=true;if(buildings.some(b=>b.type==='fire'&&b.complete)){notice('Cold winds arrive, but your campfire keeps the community safe.')}else{state.health--;notice('Cold winds strike! A campfire would have protected the camp.')}}
 if(state.health<=0){endGame(false);return}if(state.day>=5&&goals().every(Boolean))endGame(true);else if(state.day===5)notice('The first days are behind you. Complete your camp to thrive.');}
function goals(){return [buildings.filter(b=>b.type==='shelter'&&b.complete).length*4>=state.people,buildings.some(b=>b.type==='fire'&&b.complete),state.food>=30&&state.water>=20,state.day>=5]}
function endGame(win){state.ended=true;state.paused=true;state.won=win;modalKind='end';renderModal();$('modal').classList.remove('hidden');modalAction=init;updateUI()}
function updateUI(){for(let k of ['food','water','wood','stone'])$(k).textContent=Math.floor(state[k]);$('people').textContent=state.people;let capacity=buildings.filter(b=>b.type==='shelter'&&b.complete).length*4;
 $('capacity').textContent=language==='ru'?` / ${capacity} мест`:` / ${capacity} sheltered`;
 let free=villagers.filter(v=>!v.child&&!v.job).length;$('workers').textContent=language==='ru'?`${free} свободно / 8 взрослых`:`${free} free / 8 adults`;
 $('morale').textContent=tr(['Critical','Struggling','Uncertain','Hopeful'][state.health]);$('date').textContent=language==='ru'?`РАННЯЯ ВЕСНА · ДЕНЬ ${state.day}`:`EARLY SPRING · DAY ${state.day}`;
 let daypart=state.time/DAY;$('clock').textContent=`${language==='ru'?'Год':'Year'} 1  /  ${tr(daypart<.25?'Morning':daypart<.55?'Afternoon':daypart<.75?'Evening':'Night')}`;
 $('pauseBtn').innerHTML=state.paused?`▶ <span>${tr('RESUME')}</span>`:`Ⅱ <span>${tr('PAUSE')}</span>`;
 let gs=goals(),labels=[language==='ru'?`Обеспечьте жителей жильём (${Math.min(capacity,state.people)}/${state.people})`:`Shelter the community (${Math.min(capacity,state.people)}/${state.people})`,tr('Build a campfire'),language==='ru'?`Запасите еду и воду (${Math.floor(state.food)}/30 · ${Math.floor(state.water)}/20)`:`Store food and water (${Math.floor(state.food)}/30 · ${Math.floor(state.water)}/20)`,tr('See the beginning of day 5')];
 $('objectives').innerHTML=labels.map((l,i)=>`<div class="objective-item ${gs[i]?'done':''}"><span class="check">${gs[i]?'✓':''}</span>${l}</div>`).join('');let done=gs.filter(Boolean).length;$('progressText').textContent=`${done} / 4`;$('progressFill').style.width=done*25+'%';document.querySelectorAll('[data-speed]').forEach(b=>b.classList.toggle('active',+b.dataset.speed===state.speed));}
canvas.addEventListener('pointerdown',e=>{canvas.setPointerCapture(e.pointerId);drag={x:e.clientX,y:e.clientY,px:pan.x,py:pan.y,moved:false}});canvas.addEventListener('pointermove',e=>{let rect=canvas.getBoundingClientRect();hover=unproject(e.clientX-rect.left,e.clientY-rect.top);if(drag){if(Math.hypot(e.clientX-drag.x,e.clientY-drag.y)>4)drag.moved=true;if(drag.moved){pan.x=drag.px+e.clientX-drag.x;pan.y=drag.py+e.clientY-drag.y}}});canvas.addEventListener('pointerup',e=>{if(drag&&!drag.moved&&!state.paused){let r=canvas.getBoundingClientRect();command(tileAt(unproject(e.clientX-r.left,e.clientY-r.top)))}drag=null});canvas.addEventListener('pointerleave',()=>{hover=null});canvas.addEventListener('wheel',e=>{e.preventDefault();zoom=Math.max(.65,Math.min(1.7,zoom+(e.deltaY<0?.1:-.1)))},{passive:false});
$('pauseBtn').onclick=()=>{if(!state.ended){state.paused=!state.paused;updateUI()}};document.querySelectorAll('[data-speed]').forEach(b=>b.onclick=()=>{state.speed=+b.dataset.speed;updateUI()});$('modalButton').onclick=()=>{let fn=modalAction;$('modal').classList.add('hidden');if(fn)fn()};$('helpBtn').onclick=()=>{if(state.ended)return;state.paused=true;modalKind='help';renderModal();$('modal').classList.remove('hidden');modalAction=()=>{state.paused=false;updateUI()};updateUI()};$('language').onchange=e=>setLanguage(e.target.value);$('modalLanguage').onchange=e=>setLanguage(e.target.value);document.addEventListener('keydown',e=>{if(e.key==='Escape'){if(selected){selected=null;updateTools();updateHint()}else if($('modal').classList.contains('hidden')&&!state.ended){state.paused=!state.paused;updateUI()}}if(+e.key>=1&&+e.key<=6&&$('modal').classList.contains('hidden'))selectTool(tools[+e.key-1]);if(e.code==='Space'&&$('modal').classList.contains('hidden')){e.preventDefault();state.paused=!state.paused;updateUI()}});
function loop(t){let dt=Math.min((t-last)/1000,.05);last=t;update(dt);draw();requestAnimationFrame(loop)}init();requestAnimationFrame(loop);
