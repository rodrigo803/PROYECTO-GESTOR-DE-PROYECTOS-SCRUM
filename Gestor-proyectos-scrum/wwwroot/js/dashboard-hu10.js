/* =============================================================
   DASHBOARD-HU10.JS
   Inicialización responsiva de los 5 gráficos Chart.js de HU-10:
   1. Burndown Chart (Esfuerzo ideal vs. real restante)
   2. Distribución de Tareas por Estado (Doughnut con KPI central)
   3. Comparativo de Avance Semanal (vw_AvanceSemanal)
   4. Velocidad Histórica por Sprint (Capacidad vs. Compromiso vs. Completado)
   5. Carga de Esfuerzo vs. Capacidad por Desarrollador
   ============================================================= */

(function () {
    'use strict';

    function leerDatosDashboard() {
        var scriptEl = document.getElementById('dashboardHu10Data');
        if (!scriptEl) {
            return null;
        }

        try {
            var texto = (scriptEl.textContent || '').trim();
            return texto ? JSON.parse(texto) : null;
        } catch (err) {
            console.error('No fue posible interpretar los datos JSON del Dashboard HU-10:', err);
            return null;
        }
    }

    function mostrarAvisoSinChartJs() {
        var contenedores = document.querySelectorAll('[data-hu10-chart-container]');
        contenedores.forEach(function (box) {
            box.innerHTML =
                '<div class="dashboard-empty-state my-2">' +
                '<i class="bi bi-wifi-off fs-3 d-block mb-2 text-muted"></i>' +
                '<div class="fw-semibold text-dark mb-1">Biblioteca de gráficos no disponible</div>' +
                '<p class="small mb-0">Verifique su conexión para cargar Chart.js. Las tablas e indicadores numéricos siguen activos.</p>' +
                '</div>';
        });
    }

    function configurarDefaultsChartJs() {
        Chart.defaults.font.family = "'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif";
        Chart.defaults.color = '#64748b';
    }

    function renderizarBurndown(datos) {
        var canvas = document.getElementById('chartBurndown');
        if (!canvas || !Array.isArray(datos.burndown) || datos.burndown.length === 0) {
            return;
        }

        var etiquetas = datos.burndown.map(function (p) { return p.etiqueta; });
        var serieIdeal = datos.burndown.map(function (p) { return p.idealRestante; });
        var serieReal = datos.burndown.map(function (p) {
            return p.realRestante === null || typeof p.realRestante === 'undefined' ? null : p.realRestante;
        });

        new Chart(canvas, {
            type: 'line',
            data: {
                labels: etiquetas,
                datasets: [
                    {
                        label: 'Línea ideal restante (pts)',
                        data: serieIdeal,
                        borderColor: '#94a3b8',
                        backgroundColor: 'rgba(148, 163, 184, 0.1)',
                        borderWidth: 2,
                        borderDash: [6, 5],
                        pointRadius: 2,
                        pointHoverRadius: 5,
                        tension: 0,
                        fill: false
                    },
                    {
                        label: 'Esfuerzo real restante (pts)',
                        data: serieReal,
                        borderColor: '#4f46e5',
                        backgroundColor: 'rgba(79, 70, 229, 0.13)',
                        borderWidth: 3,
                        pointBackgroundColor: '#4f46e5',
                        pointBorderColor: '#ffffff',
                        pointBorderWidth: 1.5,
                        pointRadius: 4,
                        pointHoverRadius: 6,
                        spanGaps: false,
                        tension: 0.2,
                        fill: true
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: {
                    mode: 'index',
                    intersect: false
                },
                plugins: {
                    legend: {
                        position: 'top',
                        labels: {
                            usePointStyle: true,
                            boxWidth: 9,
                            padding: 16
                        }
                    },
                    tooltip: {
                        backgroundColor: '#0f172a',
                        padding: 11,
                        callbacks: {
                            label: function (ctx) {
                                if (ctx.parsed.y === null || typeof ctx.parsed.y === 'undefined') {
                                    return ctx.dataset.label + ': pendiente (fecha futura)';
                                }
                                return ctx.dataset.label + ': ' + Number(ctx.parsed.y).toFixed(2).replace(/\.00$/, '') + ' pts';
                            }
                        }
                    }
                },
                scales: {
                    x: {
                        grid: {
                            display: false
                        }
                    },
                    y: {
                        beginAtZero: true,
                        title: {
                            display: true,
                            text: 'Puntos de esfuerzo restantes'
                        },
                        grid: {
                            color: '#f1f5f9'
                        }
                    }
                }
            }
        });
    }

    function renderizarEstadosTareas(datos) {
        var canvas = document.getElementById('chartEstadosTareas');
        if (!canvas || !datos.tareasEstado) {
            return;
        }

        var t = datos.tareasEstado;
        var valores = [t.pendientes || 0, t.enProgreso || 0, t.enRevision || 0, t.finalizadas || 0];
        var suma = valores.reduce(function (acc, v) { return acc + v; }, 0);
        if (suma <= 0) {
            return;
        }

        var textoCentralPct = (typeof t.avancePonderado === 'number' ? t.avancePonderado : 0) + '%';
        var subtextoCentral = suma + (suma === 1 ? ' tarea' : ' tareas');

        var pluginTextoCentral = {
            id: 'textoCentralDoughnut',
            beforeDraw: function (chart) {
                var meta = chart.getDatasetMeta(0);
                if (!meta || !meta.data || !meta.data[0]) {
                    return;
                }
                var ctx = chart.ctx;
                var centerX = meta.data[0].x;
                var centerY = meta.data[0].y;

                ctx.save();
                ctx.textAlign = 'center';
                ctx.textBaseline = 'middle';

                ctx.font = "700 1.35rem 'Inter', sans-serif";
                ctx.fillStyle = '#0f172a';
                ctx.fillText(textoCentralPct, centerX, centerY - 9);

                ctx.font = "500 0.78rem 'Inter', sans-serif";
                ctx.fillStyle = '#64748b';
                ctx.fillText(subtextoCentral, centerX, centerY + 13);
                ctx.restore();
            }
        };

        new Chart(canvas, {
            type: 'doughnut',
            data: {
                labels: ['Pendiente', 'En progreso', 'En revisión', 'Finalizado'],
                datasets: [
                    {
                        data: valores,
                        backgroundColor: ['#f59e0b', '#0ea5e9', '#9333ea', '#16a34a'],
                        borderColor: '#ffffff',
                        borderWidth: 2,
                        hoverOffset: 6
                    }
                ]
            },
            plugins: [pluginTextoCentral],
            options: {
                responsive: true,
                maintainAspectRatio: false,
                cutout: '66%',
                plugins: {
                    legend: {
                        position: 'bottom',
                        labels: {
                            usePointStyle: true,
                            boxWidth: 9,
                            padding: 14
                        }
                    },
                    tooltip: {
                        backgroundColor: '#0f172a',
                        padding: 11,
                        callbacks: {
                            label: function (ctx) {
                                var cantidad = ctx.parsed || 0;
                                var pct = suma > 0 ? Math.round((cantidad * 1000) / suma) / 10 : 0;
                                return ' ' + ctx.label + ': ' + cantidad + ' tarea(s) (' + pct + '%)';
                            }
                        }
                    }
                }
            }
        });
    }

    function renderizarAvanceSemanal(datos) {
        var canvas = document.getElementById('chartAvanceSemanal');
        if (!canvas || !Array.isArray(datos.avanceSemanal) || datos.avanceSemanal.length === 0) {
            return;
        }

        var etiquetas = datos.avanceSemanal.map(function (s) { return 'Semana ' + s.semana; });
        var puntosGanados = datos.avanceSemanal.map(function (s) { return s.puntosGanadosSemana; });
        var avanceAcumulado = datos.avanceSemanal.map(function (s) { return s.avanceAcumulado; });

        new Chart(canvas, {
            data: {
                labels: etiquetas,
                datasets: [
                    {
                        type: 'bar',
                        label: 'Puntos ganados en la semana',
                        data: puntosGanados,
                        yAxisID: 'yPuntos',
                        backgroundColor: 'rgba(20, 184, 166, 0.78)',
                        borderColor: '#0d9488',
                        borderWidth: 1,
                        borderRadius: 6,
                        maxBarThickness: 46,
                        order: 2
                    },
                    {
                        type: 'line',
                        label: 'Avance acumulado (%)',
                        data: avanceAcumulado,
                        yAxisID: 'yPorcentaje',
                        borderColor: '#4f46e5',
                        backgroundColor: '#4f46e5',
                        borderWidth: 2.5,
                        pointRadius: 4,
                        pointHoverRadius: 6,
                        tension: 0.2,
                        order: 1
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: {
                    mode: 'index',
                    intersect: false
                },
                plugins: {
                    legend: {
                        position: 'top',
                        labels: {
                            usePointStyle: true,
                            boxWidth: 9,
                            padding: 14
                        }
                    },
                    tooltip: {
                        backgroundColor: '#0f172a',
                        padding: 11,
                        callbacks: {
                            label: function (ctx) {
                                if (ctx.dataset.yAxisID === 'yPorcentaje') {
                                    return ctx.dataset.label + ': ' + Number(ctx.parsed.y).toFixed(1) + '%';
                                }
                                return ctx.dataset.label + ': ' + Number(ctx.parsed.y).toFixed(2).replace(/\.00$/, '') + ' pts';
                            }
                        }
                    }
                },
                scales: {
                    x: {
                        grid: {
                            display: false
                        }
                    },
                    yPuntos: {
                        type: 'linear',
                        position: 'left',
                        beginAtZero: true,
                        title: {
                            display: true,
                            text: 'Puntos de esfuerzo'
                        },
                        grid: {
                            color: '#f1f5f9'
                        }
                    },
                    yPorcentaje: {
                        type: 'linear',
                        position: 'right',
                        beginAtZero: true,
                        suggestedMax: 100,
                        title: {
                            display: true,
                            text: '% Acumulado'
                        },
                        grid: {
                            drawOnChartArea: false
                        },
                        ticks: {
                            callback: function (value) {
                                return value + '%';
                            }
                        }
                    }
                }
            }
        });
    }

    function renderizarVelocidadHistorica(datos) {
        var canvas = document.getElementById('chartVelocidadHistorica');
        if (!canvas || !Array.isArray(datos.velocidadHistorica) || datos.velocidadHistorica.length === 0) {
            return;
        }

        var etiquetas = datos.velocidadHistorica.map(function (v) {
            return v.nombreSprint + ' (' + v.estado + ')';
        });
        var capacidades = datos.velocidadHistorica.map(function (v) { return v.capacidadPuntos; });
        var comprometidos = datos.velocidadHistorica.map(function (v) { return v.puntosComprometidos; });
        var completados = datos.velocidadHistorica.map(function (v) { return v.puntosCompletados; });

        new Chart(canvas, {
            type: 'bar',
            data: {
                labels: etiquetas,
                datasets: [
                    {
                        label: 'Capacidad (pts)',
                        data: capacidades,
                        backgroundColor: 'rgba(148, 163, 184, 0.50)',
                        borderColor: '#64748b',
                        borderWidth: 1,
                        borderRadius: 5,
                        maxBarThickness: 32
                    },
                    {
                        label: 'Comprometidos (pts)',
                        data: comprometidos,
                        backgroundColor: 'rgba(79, 70, 229, 0.78)',
                        borderColor: '#4338ca',
                        borderWidth: 1,
                        borderRadius: 5,
                        maxBarThickness: 32
                    },
                    {
                        label: 'Completados (pts)',
                        data: completados,
                        backgroundColor: 'rgba(22, 163, 74, 0.82)',
                        borderColor: '#15803d',
                        borderWidth: 1,
                        borderRadius: 5,
                        maxBarThickness: 32
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: {
                    mode: 'index',
                    intersect: false
                },
                plugins: {
                    legend: {
                        position: 'top',
                        labels: {
                            usePointStyle: true,
                            boxWidth: 9,
                            padding: 14
                        }
                    },
                    tooltip: {
                        backgroundColor: '#0f172a',
                        padding: 11,
                        callbacks: {
                            label: function (ctx) {
                                return ctx.dataset.label + ': ' + ctx.parsed.y + ' pts';
                            }
                        }
                    }
                },
                scales: {
                    x: {
                        grid: {
                            display: false
                        }
                    },
                    y: {
                        beginAtZero: true,
                        title: {
                            display: true,
                            text: 'Story Points'
                        },
                        grid: {
                            color: '#f1f5f9'
                        }
                    }
                }
            }
        });
    }

    function renderizarCargaDesarrolladores(datos) {
        var canvas = document.getElementById('chartCargaDesarrolladores');
        if (!canvas || !Array.isArray(datos.cargaDesarrolladores) || datos.cargaDesarrolladores.length === 0) {
            return;
        }

        var etiquetas = datos.cargaDesarrolladores.map(function (d) { return d.nombreCompleto; });
        var capacidades = datos.cargaDesarrolladores.map(function (d) { return d.capacidadPuntosSprint || 0; });
        var asignados = datos.cargaDesarrolladores.map(function (d) { return d.puntosEsfuerzoAsignados || 0; });
        var coloresAsignados = datos.cargaDesarrolladores.map(function (d) {
            return (d.capacidadPuntosSprint > 0 && d.puntosEsfuerzoAsignados > d.capacidadPuntosSprint)
                ? 'rgba(220, 38, 38, 0.82)'
                : 'rgba(14, 165, 233, 0.82)';
        });

        new Chart(canvas, {
            type: 'bar',
            data: {
                labels: etiquetas,
                datasets: [
                    {
                        label: 'Capacidad / Sprint (pts)',
                        data: capacidades,
                        backgroundColor: 'rgba(148, 163, 184, 0.45)',
                        borderColor: '#64748b',
                        borderWidth: 1,
                        borderRadius: 5,
                        barPercentage: 0.75
                    },
                    {
                        label: 'Esfuerzo asignado (pts)',
                        data: asignados,
                        backgroundColor: coloresAsignados,
                        borderColor: '#0284c7',
                        borderWidth: 1,
                        borderRadius: 5,
                        barPercentage: 0.75
                    }
                ]
            },
            options: {
                indexAxis: 'y',
                responsive: true,
                maintainAspectRatio: false,
                interaction: {
                    mode: 'index',
                    intersect: false
                },
                plugins: {
                    legend: {
                        position: 'top',
                        labels: {
                            usePointStyle: true,
                            boxWidth: 9,
                            padding: 12
                        }
                    },
                    tooltip: {
                        backgroundColor: '#0f172a',
                        padding: 10,
                        callbacks: {
                            label: function (ctx) {
                                return ctx.dataset.label + ': ' + ctx.parsed.x + ' pts';
                            }
                        }
                    }
                },
                scales: {
                    x: {
                        beginAtZero: true,
                        title: {
                            display: true,
                            text: 'Puntos por Sprint'
                        },
                        grid: {
                            color: '#f1f5f9'
                        }
                    },
                    y: {
                        grid: {
                            display: false
                        }
                    }
                }
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        var datos = leerDatosDashboard();
        if (!datos) {
            return;
        }

        if (typeof window.Chart === 'undefined') {
            mostrarAvisoSinChartJs();
            return;
        }

        configurarDefaultsChartJs();
        renderizarBurndown(datos);
        renderizarEstadosTareas(datos);
        renderizarAvanceSemanal(datos);
        renderizarVelocidadHistorica(datos);
        renderizarCargaDesarrolladores(datos);
    });
})();
