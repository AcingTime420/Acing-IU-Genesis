export const validIssueId = id => typeof id === 'string' && /^[0-9]{1,20}$/.test(id);
const done = fields => fields?.status?.statusCategory?.key === 'done';
function textInADF(node, depth=0) {
  if (depth>30 || !node || typeof node!=='object') return false;
  return (typeof node.text==='string' && !!node.text.trim()) ||
    (Array.isArray(node.content) && node.content.some(x=>textInADF(x,depth+1)));
}
export function safeLink(raw) {
  try {const u=new URL(raw); return u.protocol==='https:' && !u.username && !u.password ? u.href : null;} catch {return null;}
}
export function assess(issue, remoteLinks=null) {
  if(!issue?.fields || !issue.key) throw new Error('Issue unavailable');
  const f=issue.fields;
  const links=Array.isArray(f.issuelinks)?f.issuelinks:null;
  const children=Array.isArray(f.subtasks)?f.subtasks:null;
  const blockers=(links||[]).flatMap(l=> {
    const inward=l.inwardIssue, outward=l.outwardIssue;
    const related=inward||outward;
    const relationship=inward?l.type?.inward:l.type?.outward;
    return related && /^(is blocked by|blocked by)$/i.test(relationship||'') && !done(related.fields)
      ? [related.key] : [];
  });
  const openChildren=(children||[]).filter(c=>!done(c.fields)).map(c=>c.key);
  const docs=(remoteLinks||[]).map(l=>({title:l.object?.title||'Linked resource',url:safeLink(l.object?.url)})).filter(l=>l.url);
  const checks=[
    {label:'Issue description',state:textInADF(f.description)?'observed':'review',detail:textInADF(f.description)?'Description present':'Add or review scope and acceptance criteria'},
    {label:'Accountable assignee',state:f.assignee?'observed':'review',detail:f.assignee?'Assignee exists':'Identify a responsible owner'},
    {label:'Blocking relationships',state:links===null?'unknown':blockers.length?'review':'observed',detail:links===null?'Link field unavailable':blockers.length?blockers.join(', '):'No unresolved blockers identified by recognized link labels'},
    {label:'Subtasks',state:children===null?'unknown':openChildren.length?'review':'observed',detail:children===null?'Subtask field unavailable':openChildren.length?openChildren.join(', '):'No unresolved subtasks visible'},
    {label:'Linked resources',state:remoteLinks===null?'unknown':docs.length?'observed':'review',detail:remoteLinks===null?'Remote links unavailable':docs.length?docs.length+' HTTPS resource link(s) visible; contents not verified':'Link relevant decisions or evidence'}
  ];
  return {key:issue.key,summary:f.summary||'Untitled',status:f.status?.name||'Unknown',checks,docs,
    reviewRequired:checks.some(c=>c.state!=='observed')};
}
export async function readContext(requestJira, id) {
  if(!validIssueId(id)) throw new Error('Invalid issue context');
  const result=await requestJira('/rest/api/3/issue/'+id+'?fields=summary,status,description,assignee,issuelinks,subtasks');
  if(!result.ok) throw new Error('Issue could not be read ('+result.status+')');
  const issue=await result.json();
  let links=null;
  try {
    const response=await requestJira('/rest/api/3/issue/'+id+'/remotelink');
    if(response.ok){const payload=await response.json(); if(Array.isArray(payload)) links=payload;}
  } catch { /* Unknown is not success. */ }
  return assess(issue,links);
}
