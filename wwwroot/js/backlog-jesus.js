// HU-04. Mantiene las clases Bootstrap del diseño original; sin guardar datos en localStorage.
(() => {
  const historias = window.scrumHistorias || [];
  const responsables = window.scrumResponsables || [];
  const get = id => document.getElementById(id);
  const form = get('formHistoria');
  const lista = get('listaTareasHistoria');
  const campos = { historiaId:'IdHistoria', historiaCodigo:'Codigo', historiaComo:'Como', historiaQuiero:'Quiero', historiaPara:'Para', historiaPrioridad:'Prioridad', historiaOrden:'OrdenPrioridad', historiaEstimacion:'Estimacion', historiaEstado:'Estado', historiaCriterios:'CriteriosTexto' };

  get('filtrarHistorias')?.addEventListener('input', e => {
    const q = e.target.value.toLocaleLowerCase();
    document.querySelectorAll('#tablaHistorias tr').forEach(tr => tr.hidden = !tr.innerText.toLocaleLowerCase().includes(q));
  });

  let tareas = [];
  function resumen() {
    if (!get('resumenTareasHistoria')) return;
    get('resumenTareasHistoria').textContent = `${tareas.filter(t=>t.Estado==='Finalizado').length}/${tareas.length} finalizadas · ${tareas.filter(t=>t.Estado!=='Finalizado').reduce((s,t)=>s+(Number(t.PuntosEstimados)||0),0)} pts pendientes`;
  }
  function selectResponsable(valor) {
    const sel = document.createElement('select'); sel.className = 'form-select form-select-sm';
    let o = new Option('Sin asignar', ''); sel.appendChild(o);
    responsables.forEach(r => sel.appendChild(new Option(r.Nombre, r.IdUsuario)));
    sel.value = valor == null ? '' : String(valor);
    return sel;
  }
  function renderTareas() {
    if (!lista) return;
    lista.replaceChildren();
    tareas.forEach((t,i) => {
      const fila = document.createElement('div'); fila.className = 'border rounded p-2 bg-light';
      const cols = document.createElement('div'); cols.className = 'row g-2 align-items-end';
      const titulo = document.createElement('input'); titulo.className = 'form-control form-control-sm'; titulo.placeholder='Título de tarea'; titulo.maxLength=150; titulo.required=true; titulo.value=t.Titulo||'';
      titulo.addEventListener('input', () => {t.Titulo=titulo.value;});
      const puntos=document.createElement('input'); puntos.type='number'; puntos.className='form-control form-control-sm'; puntos.min=1;puntos.max=100;puntos.required=true;puntos.value=t.PuntosEstimados||1;
      puntos.addEventListener('input', () => {t.PuntosEstimados=Number(puntos.value);resumen();});
      const responsable=selectResponsable(t.IdResponsable);
      responsable.addEventListener('change', () => { t.IdResponsable=responsable.value?Number(responsable.value):null; });
      function col(label,control,width) {const d=document.createElement('div');d.className=`col-md-${width}`;const l=document.createElement('label');l.className='form-label small mb-1';l.textContent=label;d.append(l,control);cols.appendChild(d);}
      col('Tarea',titulo,5);col('Puntos de esfuerzo',puntos,2);col('Responsable',responsable,4);
      const d=document.createElement('div');d.className='col-md-1';const borrar=document.createElement('button');borrar.type='button';borrar.className='btn btn-outline-danger btn-sm';borrar.setAttribute('aria-label','Quitar tarea');borrar.title='Quitar tarea';borrar.textContent='×';borrar.addEventListener('click',()=>{tareas.splice(i,1);renderTareas();});d.appendChild(borrar);cols.appendChild(d);
      fila.appendChild(cols);
      const abajo=document.createElement('div');abajo.className='d-flex align-items-center gap-2 mt-2';
      const estado=document.createElement('span');estado.className='badge bg-secondary-subtle text-secondary';estado.textContent=t.Estado||'Pendiente';abajo.appendChild(estado);
      const descripcion=document.createElement('input');descripcion.className='form-control form-control-sm';descripcion.placeholder='Descripción (opcional)';descripcion.maxLength=500;descripcion.value=t.Descripcion||'';
      descripcion.addEventListener('input',()=>{t.Descripcion=descripcion.value;});abajo.appendChild(descripcion);fila.appendChild(abajo);lista.appendChild(fila);
    });resumen();
  }
  get('agregarTareaHistoria')?.addEventListener('click',()=>{if(tareas.length>=50){alert('Máximo 50 tareas.');return;}tareas.push({IdTarea:0,Titulo:'',Descripcion:'',IdResponsable:null,PuntosEstimados:1,Estado:'Pendiente'});renderTareas();});
  get('nuevaHistoria')?.addEventListener('click',()=>{
    Object.keys(campos).forEach(id=>{get(id).value=({historiaId:0,historiaPrioridad:'Media',historiaEstado:'Pendiente',historiaOrden:1}[id]??'');});tareas=[];renderTareas();
  });
  document.querySelectorAll('.editar-historia').forEach(b=>b.addEventListener('click',()=>{
    const h=historias.find(x=>x.IdHistoria==b.dataset.id); if(!h)return;
    Object.entries(campos).forEach(([id,key])=>{get(id).value=h[key]??'';});
    tareas=(h.Tareas||[]).map(t=>({...t}));renderTareas();bootstrap.Modal.getOrCreateInstance(get('historiaModal')).show();
  }));
  form?.addEventListener('submit',e=>{
    if(tareas.some(t=>!t.Titulo?.trim()||!(Number(t.PuntosEstimados)>=1&&Number(t.PuntosEstimados)<=100))){e.preventDefault();alert('Cada tarea necesita un título y de 1 a 100 puntos.');return;}
    get('tareasJson').value=JSON.stringify(tareas.map(t=>({IdTarea:t.IdTarea||0,Titulo:t.Titulo.trim(),Descripcion:t.Descripcion||null,IdResponsable:t.IdResponsable||null,PuntosEstimados:Number(t.PuntosEstimados)})));
  });
  document.querySelectorAll('.ver-historia').forEach(b=>b.addEventListener('click',()=>{
    const h=historias.find(x=>x.IdHistoria==b.dataset.id);if(!h)return;
    get('detalleHistoriaTitulo').textContent=`${h.Codigo} · ${h.Estado}`;
    get('detalleHistoriaTexto').textContent=`Como ${h.Como}, quiero ${h.Quiero}, para ${h.Para}.`;
    get('detalleHistoriaMeta').textContent=`Prioridad: ${h.Prioridad} · Estimación original: ${h.Estimacion||0} pts · ${h.TareasFinalizadas}/${h.TotalTareas} tareas · ${h.PuntosRestantes} pts pendientes`;
    get('detalleHistoriaCriterios').textContent=h.CriteriosTexto||'Sin criterios registrados';
    const box=get('detalleHistoriaTareas');box.replaceChildren();
    (h.Tareas||[]).forEach(t=>{const d=document.createElement('div');d.className='border rounded p-2 d-flex gap-2 align-items-center';const c=document.createElement('input');c.type='checkbox';c.className='form-check-input';c.checked=t.Estado==='Finalizado';c.disabled=true;const span=document.createElement('span');span.textContent=`${t.Titulo} · ${t.PuntosEstimados} pts · ${t.ResponsableNombre||'Sin asignar'} (${t.Estado})`;d.append(c,span);box.append(d);});
    if(!(h.Tareas||[]).length)box.textContent='Esta historia todavía no tiene tareas.';
    bootstrap.Modal.getOrCreateInstance(get('detalleHistoriaModal')).show();
  }));
})();
