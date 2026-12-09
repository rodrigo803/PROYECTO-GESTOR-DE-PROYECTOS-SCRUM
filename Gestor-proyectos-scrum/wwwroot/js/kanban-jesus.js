// HU-08: arrastrar estados, checklist por historia, consulta de historias terminadas
// y asignación; acciones persistidas por MVC -> Minimal API -> MySQL.
(() => {
  let datos = window.kanbanDatos || [];
  const puedeAsignar = !!window.kanbanPuedeAsignar;
  const usuario = Number(window.kanbanUsuarioActual);
  const estados = ['Pendiente','En progreso','En revisión','Finalizado'];
  const colores = ['warning','info','purple','success'];
  const get = id => document.getElementById(id);
  let actual = null, arrastrando = false;
  function moverPermitido(t) { return t && !t.EsHistoriaSinTareas && (puedeAsignar || Number(t.IdResponsable) === usuario); }
  async function enviar(accion,params) {
    const form = new FormData();
    const token=get('tokenKanban').querySelector('[name="__RequestVerificationToken"]');
    form.append('__RequestVerificationToken',token.value);
    Object.entries(params).forEach(([k,v])=>form.append(k,v==null?'':String(v)));
    const res=await fetch(accion,{method:'POST',body:form,credentials:'same-origin'});
    if (!res.ok) throw new Error((await res.text()).slice(0,200)||'No se pudo guardar el cambio.');
  }
  function contador() {
    estados.forEach((e,i)=>{
      get(`conteo-${i}`).textContent=datos.filter(t=>t.Estado===e).length;
    });
    const resumen=get('resumenKanban');resumen.replaceChildren();
    estados.forEach((e,i)=>{
      const span=document.createElement('span');span.className=`kanban-chip kanban-chip-${colores[i]}`;
      span.textContent=`${e}: ${datos.filter(t=>t.Estado===e).length}`;resumen.append(span);
    });
  }
  function refrescarResumenHistoria(idHistoria) {
    const tareas=datos.filter(t=>t.IdHistoria===idHistoria && !t.EsHistoriaSinTareas);
    const completas=tareas.filter(t=>t.Estado==='Finalizado').length;
    const restantes=tareas.filter(t=>t.Estado!=='Finalizado').reduce((n,t)=>n+t.PuntosEstimados,0);
    tareas.forEach(t=>{t.TotalTareas=tareas.length;t.TareasFinalizadas=completas;t.PuntosRestantes=restantes;});
    return { tareas, completas, restantes };
  }
  function refrescarTarjetas() {
    for(const card of document.querySelectorAll('.kanban-tarea-js')) {
      const t=datos.find(x=>x.IdTarea==card.dataset.id);if(!t)continue;
      card.dataset.estado=t.Estado;
      card.dataset.responsable=t.IdResponsable||'';
      card.dataset.puedeMover=String(moverPermitido(t));card.draggable=moverPermitido(t);
      const {completas,tareas,restantes}=refrescarResumenHistoria(t.IdHistoria);
      const info=card.querySelector('.border-top span');
      if(info)info.textContent=`${t.EsHistoriaSinTareas?'Sin tareas':t.PuntosEstimados+' pts'} · ${completas}/${tareas.length}`;
      const pendientes=card.querySelector('.border-top span:last-child');
      if(pendientes)pendientes.textContent=`${restantes} pts pendientes`;
      const responsable=card.querySelector('.d-block.text-muted');
      if(responsable)responsable.textContent=t.ResponsableNombre||'Sin asignar';
      const col=get('kanbanBoard').querySelector(`[data-col="${t.Estado}"]`);
      if(col&&card.parentElement!==col)col.append(card);
    }
    filtro();contador();
  }
  function filtro() {
    const id=get('kanbanResponsableFiltro').value;
    document.querySelectorAll('.kanban-tarea-js').forEach(card=>{
      const t=datos.find(x=>x.IdTarea==card.dataset.id);
      card.hidden=!!id&&String(t.IdResponsable)!==id;
    });
  }
  get('kanbanResponsableFiltro')?.addEventListener('change',filtro);
  async function cambiarEstado(id,estado) {
    const t=datos.find(x=>x.IdTarea==id);if(!t||!moverPermitido(t))throw Error('No puedes mover una tarea que no está asignada a ti.');
    if(!estados.includes(estado))throw Error('Estado inválido.');
    if(estado===t.Estado)return;
    await enviar(window.kanbanRutas.estado,{idTarea:id,estado});
    t.Estado=estado;
    refrescarResumenHistoria(t.IdHistoria);refrescarTarjetas();
  }
  async function asignar(id,idResponsable) {
    if(!puedeAsignar)throw Error('Solo el Scrum Master o Product Owner puede asignar responsables.');
    await enviar(window.kanbanRutas.asignar,{idTarea:id,idResponsable});
    const t=datos.find(x=>x.IdTarea==id);
    t.IdResponsable=idResponsable?Number(idResponsable):null;
    const opc=get('asignarKanban').selectedOptions[0];
    t.ResponsableNombre=idResponsable?opc?.textContent||'':null;
    refrescarTarjetas();
  }
  function mostrarDetalle(id) {
    const t=datos.find(x=>x.IdTarea==id);if(!t)return;
    actual=t.IdTarea;
    const {tareas,completas,restantes}=refrescarResumenHistoria(t.IdHistoria);
    get('tituloDetalleKanban').textContent=`${t.CodigoHistoria} · ${t.EstadoHistoria}`;
    get('textoHistoriaKanban').textContent=`Como ${t.Como}, quiero ${t.Quiero}, para ${t.Para}.`;
    get('metaHistoriaKanban').textContent=`Prioridad: ${t.Prioridad} · Estimación original: ${t.EstimacionHistoria} pts · Pendiente: ${restantes} pts`;
    get('criteriosKanban').textContent=t.CriteriosTexto||'Sin criterios registrados';
    get('resumenHistoriaKanban').textContent=`${completas}/${tareas.length} tareas terminadas · ${restantes} puntos de esfuerzo por completar`;
    const cont=get('checklistKanban');cont.replaceChildren();
    tareas.forEach(x=>{
      const label=document.createElement('label');label.className='d-flex gap-2 align-items-center border rounded p-2';
      const check=document.createElement('input');check.type='checkbox';check.className='form-check-input';check.checked=x.Estado==='Finalizado';check.disabled=!moverPermitido(x);
      check.addEventListener('change',async()=>{
        check.disabled=true;
        try{await cambiarEstado(x.IdTarea,check.checked?'Finalizado':'Pendiente');mostrarDetalle(actual);}
        catch(e){check.checked=!check.checked;get('errorKanban').textContent=e.message;check.disabled=!moverPermitido(x);}
      });
      const descripcion=document.createElement('span');descripcion.className='flex-grow-1 small';descripcion.textContent=`${x.Titulo} · ${x.PuntosEstimados} pts · ${x.ResponsableNombre||'Sin asignar'} (${x.Estado})`;
      label.append(check,descripcion);cont.append(label);
    });
    if (t.EsHistoriaSinTareas) cont.textContent='Esta historia no tiene tareas todavía. Puedes agregarlas desde Product Backlog → Editar.';
    get('nombreTareaKanban').textContent=t.EsHistoriaSinTareas ? 'Historia sin tareas: agrega tareas desde Product Backlog' : `${t.Titulo} (${t.PuntosEstimados} pts)`;
    get('cambiarEstadoKanban').value=t.Estado;get('cambiarEstadoKanban').disabled=!moverPermitido(t);
    get('asignarKanban').value=t.IdResponsable==null?'':String(t.IdResponsable);
    get('asignarKanban').disabled=!puedeAsignar||t.EsHistoriaSinTareas;
    get('guardarKanban').disabled=t.EsHistoriaSinTareas||(!moverPermitido(t)&&!puedeAsignar);
    get('errorKanban').textContent='';
    bootstrap.Modal.getOrCreateInstance(get('detalleKanban')).show();
  }
  get('guardarKanban')?.addEventListener('click',async()=>{
    const btn=get('guardarKanban');btn.disabled=true;get('errorKanban').textContent='';
    try{
      const t=datos.find(x=>x.IdTarea==actual);if(!t)throw Error('Tarea no encontrada.');
      if(puedeAsignar && get('asignarKanban').value!==String(t.IdResponsable||''))
        await asignar(actual,get('asignarKanban').value);
      if(get('cambiarEstadoKanban').value!==t.Estado)
        await cambiarEstado(actual,get('cambiarEstadoKanban').value);
      mostrarDetalle(actual);
    }catch(e){get('errorKanban').textContent=e.message;}
    finally{btn.disabled=false;}
  });
  let dragId=null;
  document.querySelectorAll('.kanban-tarea-js').forEach(card=>{
    card.addEventListener('dragstart',e=>{
      const t=datos.find(x=>x.IdTarea==card.dataset.id);
      if(!moverPermitido(t)){e.preventDefault();return;}
      dragId=t.IdTarea;arrastrando=true;e.dataTransfer.effectAllowed='move';
      e.dataTransfer.setData('text/plain',String(dragId));card.classList.add('dragging-js');
    });
    card.addEventListener('dragend',()=>{card.classList.remove('dragging-js');document.querySelectorAll('.kanban-col-js').forEach(c=>c.classList.remove('kanban-over-js'));setTimeout(()=>{arrastrando=false;},0);dragId=null;});
    card.addEventListener('click',()=>{if(!arrastrando)mostrarDetalle(Number(card.dataset.id));});
    card.addEventListener('keydown',e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();mostrarDetalle(Number(card.dataset.id));}});
  });
  document.querySelectorAll('.kanban-col-js').forEach(col=>{
    col.addEventListener('dragover',e=>{if(dragId==null)return;e.preventDefault();col.classList.add('kanban-over-js');});
    col.addEventListener('dragleave',()=>col.classList.remove('kanban-over-js'));
    col.addEventListener('drop',async e=>{
      e.preventDefault();col.classList.remove('kanban-over-js');
      if(dragId==null)return;
      try{await cambiarEstado(dragId,col.dataset.estado);}
      catch(err){alert(err.message);}
    });
  });
  contador();
})();
