using System.Text;
using System.Text.Json;

namespace DapperMany.Trace.Sinks;

/// <summary>
/// Records query executions and rewrites an HTML observability dashboard.
/// </summary>
public sealed class HtmlDashboardQueryMonitorSink : IQueryMonitorSink
{
    private readonly object _sync = new();
    private readonly string _filePath;
    private readonly List<QueryExecution> _executions = new();

    /// <summary>
    /// Initializes an HTML dashboard sink.
    /// </summary>
    /// <param name="filePath">The destination HTML file path.</param>
    /// <exception cref="ArgumentException">The file path is null or blank.</exception>
    public HtmlDashboardQueryMonitorSink(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        _filePath = filePath;
    }

    /// <inheritdoc/>
    public void Record(QueryExecution execution)
    {
        lock (_sync)
        {
            _executions.Add(execution);
            WriteDashboard();
        }
    }

    /// <summary>Serializes captured executions and writes the dashboard HTML.</summary>
    private void WriteDashboard()
    {
        var dataJson = JsonSerializer.Serialize(_executions);
        var html = DashboardTemplate.Replace("__DATA_JSON__", dataJson);
        File.WriteAllText(_filePath, html, Encoding.UTF8);
    }

    private const string DashboardTemplate = """
        <!doctype html>
        <html lang="pt-BR">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width,initial-scale=1">
        <title>DataTrace - Observability</title>
        <style>
        :root{color-scheme:dark;--bg:#090b0e;--p:#12171d;--line:#28313a;--muted:#84909d;--t:#e8edf2;--blue:#5798ef;--green:#45c58a;--red:#f06d79;--cyan:#46c4d8;--purple:#ad83e8}*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--t);font:13px/1.45 Inter,system-ui,Segoe UI,sans-serif}.shell{display:grid;grid-template-columns:235px 1fr;min-height:100vh}.side{background:#0d1116;border-right:1px solid var(--line);padding:22px 14px;display:flex;flex-direction:column;gap:25px}.brand{display:flex;align-items:center;gap:10px;padding:0 8px;font-size:18px;font-weight:700}.logo{width:30px;height:30px;border-radius:8px;background:linear-gradient(140deg,#438de9,#39c7bd);display:grid;place-items:center;color:#07121a}.brand small{display:block;color:var(--muted);font-size:9px;letter-spacing:1.4px;text-transform:uppercase}.navlabel{font-size:10px;color:#687581;letter-spacing:1.2px;text-transform:uppercase;padding:0 9px;margin-bottom:8px}.nav a{display:block;color:#aab5c0;text-decoration:none;padding:9px;border-radius:7px;margin:2px 0}.nav a.active{background:#1a2835;color:#eaf4ff}.db{padding:8px 10px;color:#cbd5df}.dot{display:inline-block;width:7px;height:7px;background:var(--green);border-radius:50%;margin-right:8px}.foot{margin-top:auto;border-top:1px solid var(--line);padding:15px 8px;color:#697682;font-size:10px}main{padding:22px 25px;max-width:1750px;width:100%;margin:auto;min-width:0}.top{display:flex;justify-content:space-between;align-items:center;gap:15px;margin-bottom:18px}.crumb{color:var(--muted);font-size:10px;letter-spacing:.7px}.heading{font-size:22px;font-weight:650;margin-top:3px}.heading span{color:#82b6ff}.range{background:var(--p);border:1px solid var(--line);padding:8px 12px;border-radius:7px;color:#aeb9c4;font-size:11px}.kpis{display:grid;grid-template-columns:repeat(5,1fr);gap:11px;margin-bottom:13px}.kpi,.panel{background:var(--p);border:1px solid var(--line);border-radius:9px}.kpi{padding:13px 15px;min-height:88px}.kl{color:var(--muted);font-size:10px;letter-spacing:.8px}.kv{font-size:23px;font-weight:650;margin-top:7px}.kn{color:#7d8995;font-size:10px}.green{color:var(--green)}.red{color:var(--red)}.blue{color:#82b6ff}.charts{display:grid;grid-template-columns:repeat(3,1fr);gap:12px;margin-bottom:13px}.panelhead{padding:13px 15px 7px;display:flex;justify-content:space-between}.pt{font-weight:600}.sub{font-size:10px;color:var(--muted)}.chart{height:175px;padding:5px 12px 10px}.chart canvas{width:100%;height:100%}.legend{padding:0 15px 11px;color:#9ba6b2;font-size:10px;display:flex;gap:12px;flex-wrap:wrap}.key{display:inline-block;width:7px;height:7px;border-radius:2px;margin-right:5px}.lower{display:grid;grid-template-columns:minmax(0,1fr) 265px;gap:12px}.toolbar{display:flex;gap:8px;align-items:center;flex-wrap:wrap;padding:11px 13px;border-bottom:1px solid var(--line)}.badge{background:#1c2b39;color:#8dbcf2;border-radius:5px;padding:3px 7px;font-size:10px}.search,select{background:#0d1217;border:1px solid #2a333d;color:var(--t);border-radius:6px;padding:8px;font-size:11px}.search{flex:1;min-width:180px}.tablewrap{overflow:auto}table{border-collapse:collapse;width:100%;min-width:850px}th{text-align:left;background:#151b21;color:#8794a1;font-size:9px;letter-spacing:.6px;padding:11px 9px}td{border-top:1px solid #242c34;padding:11px 9px;font-size:11px;vertical-align:top}tbody tr.main:hover{background:#19212a;cursor:pointer}.sql{font:11px/1.55 ui-monospace,Consolas,monospace;color:#cbd8e6;max-width:370px;overflow-wrap:anywhere}.muted{color:var(--muted)}.pill{display:inline-block;padding:3px 7px;border-radius:20px;background:#1c3029;color:var(--green);font-size:9px}.pill.fail{background:#352126;color:#ff8993}.pill.op{background:#1c2a38;color:#8dbcf2}.detail{display:none;background:#0e1318}.detail.open{display:table-row}.detail td{padding:13px 18px;color:#bdc8d3}.dg{display:grid;grid-template-columns:1fr 1fr;gap:10px}.dl{font-size:9px;color:#788694;text-transform:uppercase}.dv{font-family:ui-monospace,monospace;overflow-wrap:anywhere}.sidepanel{padding:12px 14px}.sect{padding:4px 0 14px;margin-bottom:12px;border-bottom:1px solid var(--line)}.sect:last-child{border:0}.st{font-size:10px;color:var(--muted);letter-spacing:.7px;text-transform:uppercase;margin-bottom:9px}.bar{margin:9px 0}.bm{display:flex;justify-content:space-between;gap:8px;font-size:10px;margin-bottom:5px}.bm span:first-child{overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.track{height:5px;background:#29323c;border-radius:5px}.fill{height:5px;background:linear-gradient(90deg,#438de9,#46c4d8);border-radius:5px}.footer{text-align:right;color:#66727e;font-size:10px;padding:13px}.empty{text-align:center;color:var(--muted);padding:30px}@media(max-width:1100px){.shell{grid-template-columns:190px 1fr}.kpis{grid-template-columns:repeat(3,1fr)}.charts{grid-template-columns:1fr 1fr}.charts .panel:last-child{grid-column:1/-1}.lower{grid-template-columns:1fr}.sidepanel{display:grid;grid-template-columns:1fr 1fr;gap:15px}}@media(max-width:700px){.shell{display:block}.side{display:none}main{padding:14px 10px}.top{align-items:flex-start;flex-direction:column}.kpis{grid-template-columns:1fr 1fr}.charts{grid-template-columns:1fr}.charts .panel:last-child{grid-column:auto}.sidepanel{display:block}.heading{font-size:19px}}
        </style>
        </head>
        <body>
        <div class="shell">
        <aside class="side">
        <div class="brand"><div class="logo">D</div><div>DataTrace<small>Observability</small></div></div>
        <section><div class="navlabel">Workspace</div><div class="db"><span class="dot"></span>Databases</div><div class="db" style="padding-left:25px">▣ &nbsp; sample_db</div></section>
        <section class="nav"><div class="navlabel">Monitor</div><a class="active" href="#overview">◫ &nbsp; Overview</a><a href="#executions">⌘ &nbsp; Executions</a><a href="#executions">⌕ &nbsp; SQL Explorer</a></section>
        <section class="nav"><div class="navlabel">Insights</div><a href="#operations">◷ &nbsp; Operations</a><a href="#operations">⚑ &nbsp; Failures</a></section>
        <div class="foot">DATA ACCESS MONITOR<br><span style="color:#4e5c69">Local JSONL source</span></div>
        </aside>
        <main>
        <header class="top" id="overview"><div><div class="crumb">DATABASES / SAMPLE_DB / OVERVIEW</div><div class="heading">Execution <span>Overview</span></div></div><div class="range" id="range"></div></header>
        <section class="kpis" id="kpis"></section>
        <section class="charts">
        <article class="panel"><div class="panelhead"><div><div class="pt">Execution duration</div><div class="sub">Duration by captured operation</div></div><span class="sub">MS</span></div><div class="chart"><canvas id="duration"></canvas></div><div class="legend"><span><i class="key" style="background:#5798ef"></i>Duration</span><span><i class="key" style="background:#45c58a"></i>Success</span><span><i class="key" style="background:#f06d79"></i>Failure</span></div></article>
        <article class="panel"><div class="panelhead"><div><div class="pt">Successful vs failed</div><div class="sub" id="successSub"></div></div></div><div class="chart"><canvas id="success"></canvas></div><div class="legend"><span><i class="key" style="background:#5798ef"></i>Successful</span><span><i class="key" style="background:#f06d79"></i>Failed</span></div></article>
        <article class="panel"><div class="panelhead"><div><div class="pt">Operations breakdown</div><div class="sub">Captured operation types</div></div></div><div class="chart"><canvas id="ops"></canvas></div><div class="legend" id="opsLegend"></div></article>
        </section>
        <section class="lower">
        <article class="panel" id="executions"><div class="panelhead"><div><div class="pt">Captured executions</div><div class="sub">SQL statements and runtime metadata</div></div><span class="badge" id="total"></span></div><div class="toolbar"><span class="badge" id="shown"></span><input id="search" class="search" placeholder="Search SQL, class, method or exception..." aria-label="Search executions"><select id="status" aria-label="Filter by status"><option value="all">All statuses</option><option value="success">Success</option><option value="failure">Failure</option></select><select id="operation" aria-label="Filter by operation"><option value="all">All operations</option></select></div><div class="tablewrap"><table><thead><tr><th>#</th><th>STARTED AT</th><th>SQL / COMMAND</th><th>DURATION</th><th>CALLING METHOD</th><th>OPERATION</th><th>STATUS</th></tr></thead><tbody id="rows"></tbody></table></div></article>
        <aside class="panel sidepanel" id="operations"><div class="sect"><div class="st">Top calling classes</div><div id="classes"></div></div><div class="sect"><div class="st">Slowest executions</div><div id="slowest"></div></div><div class="sect"><div class="st">Failure details</div><div id="failures"></div></div></aside>
        </section>
        <div class="footer">Data loaded from captured executions · Values calculated in browser</div>
        </main>
        </div>
        <script>
        const DATA=__DATA_JSON__;
        const $=s=>document.querySelector(s),ms=d=>{let m=String(d).match(/(\d+):(\d+):([\d.]+)/);return m?(+m[1]*3600+ +m[2]*60+ +m[3])*1000:0},fmt=n=>n>=1000?(n/1000).toFixed(2)+' s':n.toFixed(2)+' ms',date=s=>new Date(s).toLocaleString('pt-BR',{day:'2-digit',month:'2-digit',hour:'2-digit',minute:'2-digit',second:'2-digit'}),esc=s=>String(s??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
        const sorted=[...DATA].sort((a,b)=>new Date(a.StartedAt)-new Date(b.StartedAt)),values=DATA.map(d=>ms(d.Duration)).sort((a,b)=>a-b),avg=values.reduce((a,b)=>a+b,0)/(values.length||1),p95=values.length?values[Math.ceil(values.length*.95)-1]:0,failed=DATA.filter(d=>!d.Success),ok=DATA.length-failed.length,ops=[...new Set(DATA.map(d=>d.Operation))],colors=['#5798ef','#46c4d8','#ad83e8','#e6ad55','#45c58a','#f06d79'];
        $('#range').textContent=DATA.length?'◷  '+date(sorted[0].StartedAt)+' — '+date(sorted.at(-1).StartedAt):'No data';
        const cards=[['TOTAL EXECUTIONS',DATA.length,'Captured records','blue'],['AVG DURATION',fmt(avg),'Across all executions',''],['P95 DURATION',fmt(p95),'95th percentile',''],['SUCCESSFUL',ok,(DATA.length?Math.round(ok/DATA.length*100):0)+'% success rate','green'],['FAILURES',failed.length,(DATA.length?Math.round(failed.length/DATA.length*100):0)+'% failure rate',failed.length?'red':'green']];
        $('#kpis').innerHTML=cards.map(c=>`<div class="kpi"><div class="kl">${c[0]}</div><div class="kv ${c[3]}">${c[1]}</div><div class="kn">${c[2]}</div></div>`).join('');
        $('#successSub').textContent=`${ok} successful · ${failed.length} failed · ${DATA.length} total`;$('#operation').innerHTML+=ops.map(o=>`<option>${esc(o)}</option>`).join('');
        function draw(id,fn){let c=$(id),r=c.getBoundingClientRect(),d=devicePixelRatio||1;c.width=r.width*d;c.height=r.height*d;let x=c.getContext('2d');x.scale(d,d);fn(x,r.width,r.height)}
        function charts(){
        draw('#duration',(x,w,h)=>{let max=Math.max(...values,1)*1.15;x.font='9px system-ui';x.fillStyle='#83909c';for(let i=0;i<4;i++){let y=10+(h-35)*i/3;x.strokeStyle='#29323a';x.beginPath();x.moveTo(30,y);x.lineTo(w-7,y);x.stroke();x.fillText((max*(1-i/3)).toFixed(0),2,y+3)}x.strokeStyle='#5798ef';x.lineWidth=2;x.beginPath();sorted.forEach((d,i)=>{let px=36+(w-47)*(sorted.length===1?.5:i/(sorted.length-1)),py=h-23-(h-35)*ms(d.Duration)/max;i?x.lineTo(px,py):x.moveTo(px,py)});x.stroke();sorted.forEach((d,i)=>{let px=36+(w-47)*(sorted.length===1?.5:i/(sorted.length-1)),py=h-23-(h-35)*ms(d.Duration)/max;x.fillStyle=d.Success?'#45c58a':'#f06d79';x.beginPath();x.arc(px,py,3.5,0,7);x.fill()});x.fillText('Earlier',31,h-5);x.fillText('Latest',w-42,h-5)});
        draw('#success',(x,w,h)=>{let base=h-25,bw=Math.min(80,w*.23),cx=w/2-bw/2,scale=(h-42)/Math.max(DATA.length,1);x.strokeStyle='#29323a';x.beginPath();x.moveTo(15,base);x.lineTo(w-10,base);x.stroke();x.fillStyle='#5798ef';x.fillRect(cx,base-ok*scale,bw,ok*scale);x.fillStyle='#f06d79';x.fillRect(cx+bw+12,base-failed.length*scale,bw*.35,failed.length*scale);x.fillStyle='#e4ebf2';x.textAlign='center';x.font='12px system-ui';x.fillText(ok,cx+bw/2,Math.max(13,base-ok*scale-7));x.fillText(failed.length,cx+bw+12+bw*.175,Math.max(13,base-failed.length*scale-7));x.fillStyle='#84909d';x.font='10px system-ui';x.fillText('Success',cx+bw/2,h-7);x.fillText('Failure',cx+bw+12+bw*.175,h-7);x.textAlign='left'});
        draw('#ops',(x,w,h)=>{let counts=ops.map(o=>DATA.filter(d=>d.Operation===o).length),total=counts.reduce((a,b)=>a+b,0)||1,cx=w/2,cy=h/2-2,r=Math.min(w,h)*.32,a=-Math.PI/2;counts.forEach((v,i)=>{let b=a+v/total*Math.PI*2;x.beginPath();x.moveTo(cx,cy);x.arc(cx,cy,r,a,b);x.closePath();x.fillStyle=colors[i%colors.length];x.fill();a=b});x.textAlign='center';x.fillStyle='#e8edf2';x.font='bold 18px system-ui';x.fillText(DATA.length,cx,cy+4);x.fillStyle='#84909d';x.font='9px system-ui';x.fillText('EXECUTIONS',cx,cy+17);x.textAlign='left'});$('#opsLegend').innerHTML=ops.map((o,i)=>`<span><i class="key" style="background:${colors[i%colors.length]}"></i>${esc(o)}</span>`).join('')
        }
        function side(){let cls={};DATA.forEach(d=>cls[d.ClassName]=(cls[d.ClassName]||0)+1);$('#classes').innerHTML=Object.entries(cls).sort((a,b)=>b[1]-a[1]).map(([k,v])=>`<div class="bar"><div class="bm"><span title="${esc(k)}">${esc(k.split('.').slice(-2).join('.'))}</span><b>${v}</b></div><div class="track"><div class="fill" style="width:${v/(DATA.length||1)*100}%"></div></div></div>`).join('')||'No executions';$('#slowest').innerHTML=[...DATA].sort((a,b)=>ms(b.Duration)-ms(a.Duration)).slice(0,3).map(d=>`<div class="bar"><div class="bm"><span>${esc(d.MethodName)}</span><b>${fmt(ms(d.Duration))}</b></div><div class="track"><div class="fill" style="width:${ms(d.Duration)/(Math.max(...values,1))*100}%"></div></div></div>`).join('')||'No executions';$('#failures').innerHTML=failed.length?failed.map(d=>`<span class="pill fail">FAILED</span><div style="color:#dba0a7;margin:7px 0">${esc(d.Exception)}</div><div class="muted">${esc(d.MethodName)}</div>`).join(''):'<span class="green">No failures recorded</span>'}
        function rows(){let q=$('#search').value.toLowerCase(),st=$('#status').value,op=$('#operation').value;let list=DATA.map((d,i)=>({...d,_i:i})).filter(d=>(st==='all'||(st==='success'?d.Success:!d.Success))&&(op==='all'||d.Operation===op)&&[d.Sql,d.ClassName,d.MethodName,d.Operation,d.Exception||''].join(' ').toLowerCase().includes(q)).sort((a,b)=>new Date(b.StartedAt)-new Date(a.StartedAt));$('#shown').textContent=list.length+' shown';$('#total').textContent=DATA.length+' executions';$('#rows').innerHTML=list.length?list.map((d,i)=>`<tr class="main" data-id="${d._i}"><td class="muted">${i+1}</td><td class="muted">${date(d.StartedAt)}</td><td class="sql">${esc(d.Sql)}</td><td>${fmt(ms(d.Duration))}</td><td title="${esc(d.ClassName)}">${esc(d.MethodName)}</td><td><span class="pill op">${esc(d.Operation)}</span></td><td><span class="pill ${d.Success?'':'fail'}">${d.Success?'SUCCESS':'FAILED'}</span></td></tr><tr class="detail" id="d${d._i}"><td colspan="7"><div class="dg"><div><div class="dl">Calling class</div><div class="dv">${esc(d.ClassName)}</div></div><div><div class="dl">Exact duration</div><div class="dv">${esc(d.Duration)}</div></div><div><div class="dl">Records affected / read</div><div class="dv">${d.RecordsAffected??'—'} / ${d.RecordsRead??'—'}</div></div><div><div class="dl">Exception</div><div class="dv">${esc(d.Exception||'None')}</div></div><div><div class="dl">Parameters</div><div class="dv">${esc(JSON.stringify(d.Parameters))}</div></div></div></td></tr>`).join(''):'<tr><td colspan="7" class="empty">No executions match these filters.</td></tr>';document.querySelectorAll('tr.main').forEach(r=>r.onclick=()=>$('#d'+r.dataset.id).classList.toggle('open'))}
        ['search','status','operation'].forEach(id=>$('#'+id).addEventListener('input',rows));charts();side();rows();window.addEventListener('resize',charts);
        </script>
        </body>
        </html>
        """;
}
