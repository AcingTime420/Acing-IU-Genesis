import {view, requestJira, router} from '@forge/bridge';
import {readContext} from './context.js';
import './style.css';
const root=document.getElementById('app');
function el(tag, value, className){const n=document.createElement(tag);if(value!==undefined)n.textContent=value;if(className)n.className=className;return n;}
function draw(data){
  root.replaceChildren();
  const header=el('header'); header.append(el('p','GENESIS · CONTEXT GATE','eyebrow'),el('h1',data.key+' · '+data.summary),el('p','Jira status: '+data.status,'muted'));root.append(header);
  const status=el('section',undefined,'status '+(data.reviewRequired?'attention':'observed'));
  status.append(el('h2',data.reviewRequired?'Review needed':'Context recorded'),el('p','This is an evidence checklist, not approval or permission to ship. Human review remains mandatory.'));
  root.append(status);
  const list=el('section');list.append(el('h2','Decision evidence'));for(const check of data.checks){
    const item=el('article',undefined,'check');item.append(el('span',check.state.toUpperCase(),'pill '+check.state),el('h3',check.label),el('p',check.detail));list.append(item);
  }root.append(list);
  const docs=el('section');docs.append(el('h2','Linked resources'));if(!data.docs.length)docs.append(el('p','No accessible link metadata to display.','muted'));
  for(const doc of data.docs){const b=el('button',doc.title+' ↗','link');b.addEventListener('click',()=>router.open(doc.url).catch(()=>{b.textContent='Could not open link';}));docs.append(b);}
  root.append(docs);const confirm=el('section',undefined,'review');confirm.append(el('h2','Human review'),el('p','Check each source, assess unresolved risks, and obtain approval through your existing change-control process.'));
  const label=el('label');const input=document.createElement('input');input.type='checkbox';label.append(input,document.createTextNode(' I have reviewed the displayed context'));confirm.append(label);
  const feedback=el('p','No approval recorded.','muted');input.addEventListener('change',()=>{feedback.textContent=input.checked?'Review acknowledged for this view only. No authorization, persistence, or Jira change.':'No approval recorded.';});confirm.append(feedback);root.append(confirm);
  const retry=el('button','Refresh issue context','secondary');retry.addEventListener('click',load);root.append(retry);
}
async function load(){
  root.replaceChildren(el('p','Loading issue context…'));
  try {const ctx=await view.getContext();draw(await readContext(requestJira,ctx.extension?.issue?.id));}
  catch {root.replaceChildren(el('h1','Context unavailable'),el('p','The issue could not be read with your current permissions or the Jira service is unavailable. No decision can be made from missing context.'));const b=el('button','Retry','secondary');b.addEventListener('click',load);root.append(b);}
}
load();
