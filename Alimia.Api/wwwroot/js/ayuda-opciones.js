// Ayuda en línea de cada pantalla: qué hace cada botón. Se abre con el botón «?» del encabezado
// (data-ayuda="opcion:<carpeta>" o "opcion:<carpeta>/<página>"). Toda opción nueva agrega aquí su guía.
(() => {
  const lista = filas => `<dl class="preguntas">${filas.map(([boton, explicacion]) => `<dt>${boton}</dt><dd>${explicacion}</dd>`).join("")}</dl>`;
  const paso = (titulo, filas, introduccion = "") => ({
    titulo, dibujo: "", texto: (introduccion ? `<p>${introduccion}</p>` : "") + lista(filas)
  });
  const guia = pasos => ({ final: () => "Entendido", pasos });
  // El paso de una pestaña que no todos tienen: solo sale si la página la trae.
  const siHay = (pestana, pasoPestana) => document.querySelector(`[data-pestana="${pestana}"]`) ? [pasoPestana] : [];

  // Común a todas las pantallas internas.
  const encabezado = paso("Menú y encabezado", [
    ["☰ Menú", "Lleva a cada opción de Alimia. En pantallas grandes queda fijo a la izquierda."],
    ["Contraer menú", "Deja solo los íconos del menú para ganar espacio. Se recuerda en este equipo."],
    ["? Ayuda", "Abre esta guía con lo que hace cada botón de la pantalla en la que estás."],
    ["🧭 ¿Quieres que te guíe paso a paso?", "Solo para el Administrador, al pie de esta ayuda: muestra los «Primeros pasos», el orden para registrar todo (usuarios, insumos, existencias, referencias, clientes, cajas… hasta la primera venta y el cuadre). Cada paso se marca solo cuando ya está hecho e «Ir» abre la pantalla donde se hace."],
    ["🔔 Notificaciones", "Avisos de tu cuenta, como una contraseña temporal asignada o una solicitud resuelta."],
    ["☀️ / 🌙 Tema", "Cambia entre tema claro y oscuro."],
    ["Tu nombre", "Abre «Cerrar sesión» y, a los administradores, «Mi cuenta y seguridad»."]
  ]);

  registrarGuias({
    "opcion:inicio": guia([
      paso("Inicio", [["☰ Menú", "Desde aquí eliges la opción con la que vas a trabajar. Ves las que tu perfil tiene permitidas; el Administrador las asigna en Administración."]],
        "Es la portada de Alimia."),
      encabezado
    ]),

    "opcion:productos": guia([
      paso("Pestañas", [
        ["Insumos", "Alertas, lista de insumos, consumo y pedidos por confirmar."],
        ["Referencias", "Lo que la empresa produce y vende, con su precio, su costo de hoy y la ganancia por unidad (en rojo si se pierde). «Nueva referencia» y ✏️ abren su formulario con la receta; 🗑️ la desactiva."],
        ["Proveedores", "A quién se le compra: «Nuevo proveedor» crea uno (nombre, NIT, contacto, teléfono…), ✏️ lo edita y 🗑️ lo desactiva (no se puede si tiene pedidos por llegar). Qué insumo vende cada uno se pone en el formulario del insumo."]
      ]),
      paso("Alertas", [
        ["Agotado · Por agotarse · Por vencer", "Muestran los insumos que necesitan atención."],
        ["Ver todos", "Filtra la lista de insumos por esa alerta."]
      ], "Aquí se analiza el inventario: lo ve el Administrador y los perfiles a los que les dé acceso. Las entradas y salidas del día se registran en «Registro»."),
      paso("Lista de insumos", [
        ["+ Nuevo insumo", "Abre el formulario para crear un insumo."],
        ["Buscar insumo", "Filtra por nombre o código mientras escribes."],
        ["Categoría", "Muestra solo los insumos de esa categoría."],
        ["Filtros", "Muestra los estados: Todos, Agotado, Por agotarse, Por vencer o Normal."],
        ["Nombre ↕", "Ordena la lista de la A a la Z o al revés."],
        ["Casillas y «Desactivar seleccionados»", "Marca varios insumos y desactívalos de una vez. Antes te pregunta."],
        ["Filas y ‹ ›", "Cuántos insumos ver por página y cómo pasar de página."],
        ["En bodega", "Al pie de la lista: la plata guardada en los insumos que estás viendo (existencias × costo), sumando todas las páginas."]
      ]),
      paso("Acciones de cada insumo", [
        ["Pedir", "Eliges a quién le pides y la cantidad se propone en cómo él lo vende (bultos, bloques…), con su precio de lista; ajústala con − y +. Llena el precio por unidad o el valor total (el otro sale solo); si el precio cambió, queda en su lista. «Guardar» deja el pedido pendiente de llegada."],
        ["Registrar salida", "Descuenta de las existencias lo que sale. Elige el motivo: se usó, se dañó o se perdió, o se venció. Solo lo que se usó cuenta en la gráfica de consumo."],
        ["✏️ Editar", "Abre el formulario del insumo para cambiar sus datos."],
        ["🗑️ Desactivar", "Lo quita de la lista. Antes te pregunta."]
      ]),
      paso("Consumo y pedidos", [
        ["Semana · Mes · Trimestre · Año", "Periodo que muestra la gráfica de consumo."],
        ["Insumo", "Escribe para ver el consumo de un insumo en particular."],
        ["‹ › Pedidos por confirmar", "Pasa entre los pedidos que aún no han llegado."],
        ["Confirmar llegada", "Registra que el pedido llegó y suma la cantidad a las existencias. El costo del insumo se actualiza con el valor que se escribió al pedir. Antes te pregunta."]
      ]),
      encabezado
    ]),

    "opcion:registro": guia([
      paso("Registrar entradas, salidas y conteos", [
        ["Entrada · Salida · Conteo", "Elige qué vas a registrar: lo que llega a la bodega, lo que sale, o lo que contaste de verdad."],
        ["Insumo", "Escribe el nombre o el código y elige el insumo de la lista (con clic o con las flechas y Enter)."],
        ["Motivo", "En Entrada: compra o devolución (vuelve sin usar). «Compra» solo aparece si el administrador te dio el permiso de registrar compras. En Salida: se usó, se dañó o se perdió, o se venció."],
        ["Proveedor", "Solo en compras: a quién se le compró, de los que venden ese insumo. Con proveedor, la cantidad va en cómo él lo vende (bultos, bloques…) y se convierte sola a la unidad de medida."],
        ["Cantidad", "Cuánto entra o sale, en la unidad que aparece al lado. Una salida no puede ser mayor a lo que hay."],
        ["Precio por unidad · Valor pagado", "Solo en compras: llena el que sepas y el otro sale solo. Con eso se actualiza el costo del insumo (promedio) y el precio del proveedor. Si los dejas vacíos, entra al costo de hoy."],
        ["Fecha de vencimiento", "Solo en entradas: la del empaque. Déjala vacía si el insumo no vence. Si aún queda de un lote que vence antes, la alerta sigue por ese."],
        ["Cantidad contada", "Solo en Conteo: lo que hay de verdad en la bodega. No te muestra antes lo que dice el sistema, para que cuentes sin influencias. Al guardar te dice la diferencia y queda un ajuste con tu nombre."],
        ["Pedidos por recibir", "Solo en Entrada: los pedidos que hizo el Administrador y aún no llegan. «Recibir» te pide la fecha de vencimiento (si vence) y el valor del pedido (trae el pactado; si la factura dice otro, corrígelo) y suma lo que llegó a las existencias a ese valor."],
        ["Registrar entrada / Registrar salida / Guardar conteo", "Guarda el movimiento con tu nombre y la hora, y cambia las existencias."]
      ], "Lo usan los perfiles con acceso a Registro. Las existencias, alertas y pedidos se revisan en Inventario."),
      encabezado
    ]),

    "opcion:productos/editar": guia([
      paso("Información general", [
        ["← Volver", "Regresa al Inventario sin guardar."],
        ["Nombre, Código, Categoría y Costo por unidad", "Datos obligatorios (*) del insumo. El código no se puede repetir. El costo es por cada unidad de medida y se actualiza solo con cada compra (promedio); cámbialo aquí solo para corregirlo."],
        ["Descripción", "Nota opcional sobre el insumo."]
      ]),
      paso("Control de inventario", [
        ["Cantidad en existencia − / +", "Solo al crear: lo que ya hay en bodega. Queda como entrada en el historial."],
        ["Existencias actuales", "Solo al editar: no se cambian aquí, sino con pedidos y salidas."],
        ["Stock mínimo", "Por debajo de esta cantidad el insumo se marca «Por agotarse»."],
        ["Unidad de medida, Ubicación y Fecha de vencimiento", "Cómo se mide, dónde está guardado y cuándo vence."],
        ["Precio de venta", "A cuánto se vende por unidad de medida, si también se le vende a clientes (Ventas › Nueva venta). Vacío: no se vende."]
      ]),
      paso("Proveedores y precios", [
        ["+ Agregar proveedor", "Agrega una fila: el proveedor, en qué unidad lo vende (bulto, bloque, kg…), cuánto trae en la unidad de medida (un bulto trae 50 kg) y su precio. Si lo vende en la misma unidad de medida, trae 1."],
        ["🗑️ Quitar proveedor", "Quita la fila: ese proveedor deja de aparecer al pedir y comprar este insumo."],
        ["Precio", "El de una unidad como la vende el proveedor. Se actualiza solo con cada pedido o compra."]
      ], "Con esto, al pedir o comprar, la cantidad va en la presentación de cada proveedor y el total se calcula solo. Los proveedores se crean en Inventario › Proveedores."),
      paso("Imagen y guardar", [
        ["Seleccionar archivo", "Sube una foto PNG o JPG de hasta 1 MB. La vista previa se actualiza al momento."],
        ["Quitar imagen", "Borra la foto del insumo."],
        ["Cancelar", "Vuelve al Inventario sin guardar."],
        ["Crear insumo / Guardar cambios", "Guarda el insumo."]
      ]),
      encabezado
    ]),

    "opcion:produccion": guia([
      paso("Plan del día", [
        ["Fecha", "El día que vas a planear o revisar. Cada día tiene su plan."],
        ["Capacidad del día", "Cuántas unidades se pueden producir ese día. Un plan nuevo propone la del último plan."],
        ["Planeado", "Cuánto producir de cada referencia. La barra suma lo planeado contra la capacidad y se pone roja si la pasa."],
        ["Guardar plan", "Guarda lo planeado. Las referencias en 0 salen del plan (salvo las que ya se produjeron)."],
        ["Insumos para lo que falta producir", "Lo que gasta, según cada receta, lo que aún no se produce, frente a lo que hay en bodega. En rojo, lo que falta: pídelo en Inventario."]
      ], "Capacidad y planeado los cambia solo el administrador; los demás ven el plan y registran lo que sale. Las referencias y sus recetas se crean en Inventario › Referencias."),
      paso("Registrar lo producido", [
        ["Registrar", "Cuántas salieron de verdad. Descuenta de la bodega los insumos que gastó según la receta y suma esas unidades al producto terminado, a lo que costaron sus insumos. Si en el sistema no alcanza algún insumo, no deja: primero registra la entrada o haz un conteo en Registro."],
        ["Producido", "Lo que salió y lo que costó cada unidad. Ya no se puede volver a registrar; si no cuadra, corrígelo con un conteo."]
      ]),
      paso("Producto terminado", [
        ["Existencias · Costo c/u · Valor", "Lo que está listo para vender, lo que cuesta cada unidad (promedio de lo producido) y cuánta plata hay guardada."],
        ["Contar", "Al cerrar la semana, cuenta lo que hay de verdad. Si no cuadra con el sistema, queda un ajuste con tu nombre y te dice la diferencia."]
      ]),
      encabezado
    ]),

    "opcion:ventas": guia([
      paso("Nueva venta", [
        ["Cliente", "A quién le vendes. Al elegirlo cambian los precios: salen de su lista. «Sin cliente» vende a precio base."],
        ["Sale de", "Solo si tienes tu planilla de ruta de hoy abierta: «Mi planilla de ruta» vende de lo que llevas (y al cerrar la planilla no se cobra otra vez); «La planta», del producto terminado de la bodega."],
        ["Cantidad", "Cuántas vendiste de cada referencia. No deja más de lo que «Hay»: en la planta o, desde la ruta, lo que te queda en la planilla."],
        ["Cómo pagó", "Efectivo, transferencia o tarjeta; «A crédito» solo con cliente (queda debiendo). En efectivo, la plata entra a tu caja (si no tienes, a la principal)."],
        ["¿A qué cuenta llegó?", "Con transferencia o tarjeta: la cuenta (Nequi, banco…) a la que entró la plata. Sale solo si hay cuentas creadas en Caja."],
        ["Insumos", "Solo al vender desde la planta: los insumos que tienen precio de venta en Inventario, a ese precio (las listas no les aplican). Salen del inventario de insumos."],
        ["Registrar venta", "Guarda la venta con su precio y saca el producto de donde salió (la bodega o tu planilla de ruta)."]
      ], "El precio no se cambia al vender: lo define el administrador en Clientes › Listas de precios."),
      paso("Ventas del día", [
        ["Día", "Las ventas de ese día y cuánto se vendió (las anuladas no suman)."],
        ["Ver", "Lo vendido, a qué precio, cómo se pagó y de dónde salió. El administrador puede anularla escribiendo el motivo: el producto vuelve a la bodega o, si salió de la ruta, a la planilla (que debe estar abierta)."]
      ], "Cada vendedor ve sus ventas; el administrador ve las de todos."),
      paso("Planilla de ruta", [
        ["Día · Vendedor", "La planilla de ese día. El vendedor ve la suya; el administrador elige de quién."],
        ["Abrir planilla", "Empieza la planilla del día con una lista de precios (sin lista, precio base). «Ayer» trae lo que quedó en la planilla anterior. No se abre si la anterior sigue abierta."],
        ["Registrar cargue", "Lo que se lleva en cada cargue (hasta 3 al día). Sale del producto terminado de la planta."],
        ["A clientes", "Lo que salió de la planilla en ventas a clientes («Nueva venta» › Sale de: Mi planilla de ruta). Se cobró en esas ventas, con el precio de cada cliente."],
        ["Cerrar planilla", "Anota por referencia las devoluciones (vuelven a la planta), los cambios (se pierden) y lo que queda en el vehículo (será «Ayer» mañana). Lo demás es lo vendido, al precio de la lista."],
        ["Domicilios · Descuentos", "Al cerrar: cuántos domicilios hizo y el valor de cada uno (suman al total; trae el último valor que usó) y los descuentos con su motivo (restan)."],
        ["Transferencias · Gastos de la ruta", "Al cerrar: lo que le pagaron por transferencia (entra a cada cuenta) y lo que pagó en la ruta, como combustible (sale de su caja con su categoría). «Efectivo a entregar» es el total menos las dos cosas: entra a su caja."],
        ["Reabrir", "Solo el administrador, y si aún no hay una planilla posterior: lo devuelto sale otra vez de la planta y la plata, las transferencias y los gastos se reversan, para corregir y volver a cerrar."],
        ["Imprimir", "Imprime la planilla sin menú ni botones, con el resumen del dinero. Abierta sale en blanco para llenar a mano."]
      ]),
      paso("Quincena", [
        ["Mes y quincena", "Del 1 al 15 o del 16 al fin de mes."],
        ["Vendido", "Lo que vendió cada vendedor: contado, crédito y planillas cerradas (las anuladas no suman)."],
        ["Días · Fijo · Porcentaje · Vales", "Días que vendió o tuvo planilla, su fijo (por día o por quincena), el porcentaje (sobre todo lo vendido o sobre lo cobrado) y los vales que se le dieron en Caja."],
        ["A pagar", "Fijo + porcentaje − vales. En rojo, si los vales pasaron de lo que ganó."],
        ["Forma de pago", "Solo el administrador: el fijo (por día trabajado o por quincena, y cuánto), el porcentaje y sobre qué se saca."],
        ["Tramos", "En la forma de pago, opcional: «desde tanto en la quincena, tal porcentaje». Si la quincena llega a un tramo, gana el porcentaje del tramo más alto que alcanzó, sobre toda la base. Debajo de cada porcentaje se ve cuál le tocó."],
        ["Pagar", "Solo el administrador, desde el último día de la quincena: sale de la caja que elija y queda guardado cómo se calculó. Esa quincena ya no recibe vales."]
      ], "El vendedor ve solo la suya."),
      encabezado
    ]),

    "opcion:caja": guia([
      paso("Cajas", [
        ["Saldo", "Lo que entró menos lo que salió. Las ventas de contado y las planillas cerradas (efectivo, transferencias y gastos de la ruta) entran solas; anular una venta o reabrir una planilla las saca."],
        ["Anotar movimiento", "Un gasto o costo (sale plata) o un ingreso (entra) en una de tus cajas, con su categoría, valor, fecha y detalle. No deja sacar más de lo que hay."],
        ["Transferir", "Pasa plata de una de tus cajas a otra, por ejemplo cuando entregas el efectivo del día en la principal."],
        ["Cuadrar", "Cuenta la plata y escribe cuánta hay. Si no cuadra, la diferencia queda como faltante o sobrante con tu nombre y el saldo pasa a ser lo contado."],
        ["Dar vale", "Solo el administrador: un adelanto a un vendedor que sale de una caja y se descuenta de su quincena en Ventas › Quincena."],
        ["Nueva caja · Editar", "Solo el administrador: nombre, efectivo o cuenta, responsable y saldo inicial. «Caja principal» recibe el efectivo de quien no tiene caja propia."],
        ["Desactivar", "Solo el administrador. No deja si la caja tiene plata (transfiérela primero) ni si es la principal."]
      ], "Cada persona ve las cajas a su cargo; el administrador ve todas."),
      paso("Movimientos", [
        ["Caja · Día", "Lo que entró y salió ese día en tus cajas o en una sola, del más reciente al más antiguo."],
        ["Entró · Salió", "La suma de lo que entró y salió ese día."]
      ]),
      paso("Por cobrar · Por pagar", [
        ["Por cobrar", "Ventas a crédito que los clientes aún deben: total, lo abonado y lo que falta. Si se anula la venta, sale de aquí y sus abonos salen de la caja."],
        ["Abonar", "Lo que pagó el cliente y a qué caja entró: una tuya o cualquier cuenta (si transfirió). No puede pasar de lo que debe."],
        ["Por pagar", "Pedidos recibidos que aún se les deben a los proveedores. Todo pedido que llega queda aquí."],
        ["Pagar", "Cuánto se le pagó al proveedor y de qué caja tuya salió. No deja sacar más de lo que hay en la caja ni más de lo que se debe."]
      ]),
      paso("Categorías", [
        ["Nueva categoría · Editar", "Solo el administrador: nombre (ej.: Gasolina), si es costo, gasto o ingreso, y el área a la que se carga. Con eso sale el estado de resultados."],
        ["Desactivar", "Ya no se puede elegir; los movimientos que la usan la conservan."]
      ]),
      encabezado
    ]),

    "opcion:resultados": guia([
      paso("Período", [
        ["Desde · Hasta · Ver", "El período a revisar (hasta un año). Al entrar, del primer día del mes hasta hoy."]
      ], "Es solo para consultar: aquí no se cambia nada."),
      paso("Estado de resultados", [
        ["Ventas por vendedor", "Lo vendido a clientes y en planillas cerradas (las anuladas no suman) y qué parte del total es de cada uno."],
        ["Ventas por cliente", "Lo que compró cada cliente en el período y qué parte del total es suyo. Las ventas sin cliente y las planillas de ruta van cada una en su renglón."],
        ["Costo de lo vendido", "Lo que costó producir cada unidad vendida, según su receta, más lo que costaban los insumos vendidos."],
        ["Pérdidas y ajustes", "Insumos usados fuera de producción, perdidos o vencidos, cambios en ruta y lo que no cuadró al contar (un sobrante resta)."],
        ["Costos anotados en Caja", "Movimientos de Caja con categoría de costo (mano de obra, arriendo…)."],
        ["Utilidad bruta", "Ventas menos todo lo anterior."],
        ["Gastos por área", "Movimientos de Caja con categoría de gasto, por área; en Ventas, también las comisiones pagadas de las quincenas que terminan en el período."],
        ["Otros ingresos · Utilidad del período", "Lo que entró con categoría de ingreso y lo que queda al final. «De las ventas» dice qué parte de las ventas es cada valor."],
        ["Imprimir", "Imprime el estado de resultados del período, sin menú, fechas ni botones."]
      ]),
      paso("Inventario valorizado", [
        ["Al empezar · Al terminar", "Lo que había de cada referencia e insumo al empezar y al terminar el período."],
        ["Costo c/u · Valor", "Su costo de hoy y lo que vale esa cantidad."]
      ]),
      encabezado
    ]),

    "opcion:clientes": guia([
      paso("Clientes", [
        ["Nuevo cliente · Editar", "Nombre (obligatorio), NIT o cédula (no se repite), contacto, teléfono, dirección y su lista de precios."],
        ["Lista de precios", "Lo que paga por cada referencia. Sin lista, paga el precio base de la referencia."],
        ["Desactivar", "Ya no aparece para venderle; lo que se le vendió queda en el historial."]
      ], "Crear y cambiar clientes y listas es del administrador; los demás solo los ven."),
      paso("Listas de precios", [
        ["Nueva lista · Editar", "Nombre (ej.: Restaurantes) y el descuento en % sobre el precio base de cada referencia."],
        ["Precio especial", "Opcional, por referencia: reemplaza al del descuento solo en esa. Vacío, usa el descuento."],
        ["Queda", "Lo que paga el cliente por cada referencia con esa lista, redondeado al peso."],
        ["Desactivar", "No deja si algún cliente la usa: primero cámbiale la lista."]
      ], "El precio base de cada referencia se pone en Inventario › Referencias."),
      encabezado
    ]),

    "opcion:productos/referencia": guia([
      paso("Información general", [
        ["← Volver · Cancelar", "Regresa a Inventario › Referencias sin guardar."],
        ["Nombre, Código y Precio de venta", "Datos obligatorios (*). El código no se puede repetir. El precio es el de una unidad."],
        ["Peso por unidad", "Opcional, en gramos."]
      ], "Una referencia es lo que la empresa produce y vende."),
      paso("Receta", [
        ["Rinde", "Cuántas unidades salen de la receta. Escríbela como se prepara: si con un lote salen 100, pon 100; si es por unidad, 1."],
        ["+ Agregar insumo", "Agrega una fila: el insumo y cuánto lleva todo lo que rinde, en la unidad de medida del insumo (la que aparece al lado)."],
        ["Cuesta", "Lo que vale esa cantidad con el costo de hoy del insumo."],
        ["🗑️ Quitar insumo", "Quita la fila de la receta."]
      ]),
      paso("Costo y guardar", [
        ["Costo", "Toda la receta, una unidad (receta ÷ rinde), el precio y la ganancia por unidad con su porcentaje. Se calcula mientras escribes y cambia solo cuando cambia lo que cuestan los insumos."],
        ["Crear referencia / Guardar cambios", "Guarda la referencia y vuelve a la pestaña Referencias."]
      ]),
      encabezado
    ]),

    "opcion:asistencia": guia([
      paso("Mi asistencia", [
        ["Marca tu ingreso · Marcar ingreso", "Aparece cuando no estás en turno. Te pide una foto y registra tu ingreso con la hora del sistema."],
        ["Tomar foto · Repetir · Adjuntar foto", "Usa la cámara o, si no abre, adjunta una foto. La foto solo se guarda mientras dura tu turno."],
        ["✓ Ingreso marcado · Marcar salida", "Ya en turno, la tarjeta se pone verde con la hora de tu ingreso y el tiempo que llevas. Al terminar, marca tu salida: se registra y se borra la foto. Antes te pregunta."]
      ], "Para marcar desde tu celular, con tu propia sesión. Administradores y Desarrollador no marcan: supervisan."),
      paso("Hoy (solo Administrador)", [
        ["Plano", "Solo el personal que marca (Inventario y Consulta). Un recuadro por sede (Restaurante, Fábrica de arepas) con sus áreas y las personas activas. Quien ya salió pasa al «Fuera de turno» de su sede, con su hora de salida. El área de cada persona se asigna en Administración."],
        ["Todas · Restaurante · Fábrica…", "Elige qué sede ver, o todas. El número dice activos de quienes marcaron hoy. Se recuerda en este equipo."],
        ["Mapa de la sede", "Cada sede se ve como el lugar desde arriba, con su entrada. Cada área es un cuarto ilustrado (cocina, salón, caja, asador, banda, bodega…) y cada persona activa aparece en su puesto, trabajando."],
        ["Activo · Fuera de turno", "El punto de color dice el estado: se pone solo al marcar la entrada o la salida."],
        ["Figura de una persona", "Muestra su nombre, cargo, estado y hora de entrada."],
        ["📷 Ver foto", "En la ficha o en la lista: la foto de la entrada mientras la persona está en turno."],
        ["Lista", "Las mismas personas en una tabla agrupada por sede, con su cargo, área, entrada, salida y medio. «Sin salida» significa que no la marcó y el turno se cerró solo a las 16 horas. Cada sede muestra 10 filas por página; cambia de página con los números al final de su grupo."],
        ["En vivo", "La pantalla se actualiza sola cada minuto; muestra la hora de la última actualización."]
      ]),
      paso("Tablets de marcación (solo Administrador)", [
        ["Autorizar este equipo", "Convierte el equipo donde estás en tablet de marcación. Después cierra tu sesión en él."],
        ["Abrir marcación", "Abre la pantalla donde cada persona marca con su cédula, sin contraseña."],
        ["Desactivar", "Esa tablet deja de poder marcar asistencia. Antes te pregunta."]
      ]),
      encabezado
    ]),

    "opcion:asistencia/tablet": guia([
      paso("Marcar asistencia en la tablet", [
        ["Cédula y Continuar", "Escribe tu cédula. El sistema sabe si te toca marcar entrada o salida."],
        ["Tomar foto · Repetir · Adjuntar foto", "Solo para la entrada. La foto se borra al marcar la salida."],
        ["Marcar entrada / Marcar salida", "Registra la hora del sistema. Luego la pantalla vuelve sola a pedir la cédula."],
        ["Cancelar", "Vuelve a pedir la cédula sin marcar nada."]
      ])
    ]),

    "opcion:seguridad": guia([
      paso("Seguridad de tu cuenta", [
        ["Cambiar contraseña", "Abre la pantalla para poner una contraseña nueva. Cierra tus otras sesiones."],
        ["❔ ¿Cómo funciona? (App autenticadora)", "Guía paso a paso para configurar el código de 6 dígitos del celular."],
        ["Agregar passkey", "Registra este equipo o tu celular para entrar con huella, rostro o PIN."],
        ["Eliminar", "Borra una passkey, por ejemplo, de un equipo que ya no usas. Antes te pregunta."],
        ["❔ ¿Cómo funciona? (Passkeys)", "Explica qué es una passkey y cómo agregarla."]
      ]),
      encabezado
    ]),

    "opcion:puntoventa": guia([
      paso("Vender", [
        ["Lector", "Escanea cada prenda con la pistola (o escribe su nombre y pulsa Enter). Si la escaneas otra vez, suma una más."],
        ["Cantidad · 🗑️", "Cambia cuántas lleva o quita la prenda de la venta."],
        ["Cobrar", "Marca cómo pagó. Si pagó una parte con cada forma (ej. efectivo y transferencia), marca las dos y escribe cuánto fue en una: la otra se llena con lo que falta. En efectivo, escribe con cuánto paga y verás el cambio. Al cobrar se descuenta del inventario y entra a Caja."],
        ["Cobrar e imprimir · Solo cobrar", "Las dos guardan la venta igual. «Cobrar e imprimir» (también con Enter) saca el tiquete; «Solo cobrar» no imprime y deja Vender listo para el próximo cliente. El aviso te dice el número del tiquete."],
        ["Vaciar", "Quita todas las prendas (y el cambio, si hay uno) para empezar de nuevo."],
        ["Quitar cambio", "Aparece en un cambio: lo deja sin descontar si el cliente se arrepiente."],
        ["¿Quién vendió? (al cobrar)", "El equipo es de todos: escoge en cada venta a la persona que atendió. La venta, el tiquete («Atendió») y la gráfica de Ventas por vendedor quedan a su nombre, no al de quien abrió la sesión."],
        ["Precio de cada prenda (al cobrar)", "Llega con el del inventario. Si por esta venta cobras más por una prenda, súbelo aquí: el tiquete, la caja y las ventas quedan con ese precio y el inventario no cambia. No se puede bajar: para rebajar, usa el descuento."],
        ["Descuento (al cobrar)", "Si le rebajas, escribe cuánto en pesos. Sale de lo que paga, el tiquete lo muestra y las ventas cuentan lo que de verdad pagó. Si después devuelve una prenda, se le devuelve lo que pagó por ella, con su parte del descuento."],
        ["Billetes $20.000 · $50.000 · $100.000", "Al cobrar en efectivo, toca el billete con que paga en vez de escribirlo y Alimia calcula el cambio."]
      ], "El tiquete no es factura electrónica."),
      ...siHay("entrada", paso("Entrada", [
        ["Llegó mercancía · Ingresar prenda existente", "Si llegó más de una prenda que ya está en el inventario, no la registres otra vez: toca este botón y escógela de la lista, o escribe su nombre, color o talla (ej. camisa azul M). Escribe cuántas llegaron y se suman a la misma prenda, con su mismo código."],
        ["Llegó mercancía · + Prenda nueva", "Crea la prenda con su nombre, su color (escógelo de la lista; los colores se crean abajo, en Colores), su talla, categoría, sección (Venta local o Venta promoción: cada una tiene su meta de venta), precio y cuántas llegaron. Cada color y talla es una prenda distinta, con su propio código. Alimia le da su código e imprime sus etiquetas. Si ya existe una con ese nombre, color y talla, te pregunta y le suma las que llegaron (mismo código, sin otra fila)."],
        ["Etiquetas: una por cada prenda · una sola para todas · no imprimir", "Todas las de una prenda llevan el mismo código. Con «Una sola para todas» no etiquetas cada prenda: al vender escaneas esa etiqueta y pones la cantidad."],
        ["Colores · Agregar", "Primero toca el círculo del tono (o el último cuadro para escoger otro); sin tono no se crea. Luego escribe el nombre (ej. Azul) y Agregar. Es la lista que sale al crear o editar una prenda, y su tono es el círculo que ves en Consultar."],
        ["Colores · ✔ · 🗑", "Cambia el tono o el nombre y toca ✔: si cambias el nombre, cambia también en sus prendas. 🗑 elimina un color solo si ninguna prenda lo usa."],
        ["Devoluciones · N.º del tiquete", "Abre la ventana de devoluciones: escribe el número que sale arriba en el tiquete del cliente y verás lo que se llevó."],
        ["¿Cuántas devuelve?", "Escribe cuántas devuelve de cada prenda; abajo ves cuánto vale (lo que pagó, con su parte del descuento)."],
        ["Devolver la plata", "Las prendas vuelven al inventario, dejan de contar como vendidas y la plata sale de la caja por donde pagó. Si pagó con varias formas, primero sale de lo que pagó en efectivo."],
        ["Hacer un cambio", "Te lleva a Vender: escanea lo que se lleva (debe valer al menos lo devuelto) y lo devuelto se descuenta. Paga solo la diferencia, que es lo único que suma a las ventas: la venta original no cambia. Se guarda al cobrar."]
      ], "Usa rollo térmico adhesivo continuo para las etiquetas.")),
      ...siHay("caja", paso("Caja", [
        ["¿Quién tiene la caja? · Base · Guardar base", "Elige la persona que va a estar en la caja, escribe el efectivo con que abre y pulsa «Guardar base». El turno queda a nombre de esa persona, sin importar con qué usuario se entró. Si te equivocaste, corrige y guarda otra vez. Después de cerrar, la caja nueva empieza sin persona y sin base."],
        ["Caja de hoy", "La ven todos y lo vendido se llena solo con las ventas. Cuenta desde el comienzo del día o, si ya se cerró hoy, desde el último cierre. Muestra la base, lo vendido en efectivo, por transferencia y con tarjeta (sin lo devuelto) y el total vendido hoy, sin contar la base."],
        ["Retirar plata", "Para cuando alguien saca plata de lo vendido en el día: escribe cuánto, si fue en efectivo o por transferencia (y de qué cuenta sale), quién la retira y para qué. Queda anotado con la hora en esa misma ventana («Plata retirada») y en el resumen que se imprime al cerrar, y se resta en «Efectivo que debe haber» (la base más lo vendido en efectivo, menos lo retirado) o, si fue por transferencia, en «Transferencias que quedan». El total vendido no cambia. No deja retirar más de lo que hay: en efectivo, lo que hay en la caja; por transferencia, lo vendido por transferencia desde el último cierre. Si abriste con base, guárdala primero."],
        ["Retirar plata · Anular", "Solo el administrador: si un retiro quedó mal escrito, pulsa «Anular» al lado, escribe por qué y «Confirmar». La plata vuelve a contar en la caja y el retiro queda tachado, con quién lo anuló y el motivo. Solo se puede antes de cerrar la caja."],
        ["Cerrar caja", "Al terminar el día, o cuando alguien entrega la caja antes de irse: guarda la base y lo vendido hasta ese momento a nombre de quien tiene la caja (si no se ha elegido, la pide), imprime el resumen y la caja vuelve a empezar."],
        ["Cerrar ese turno", "Sale solo si un día anterior (de los últimos 7) quedó sin cerrar: elige quién tenía la caja y se cierra hasta el final de ese día. No toca la caja de hoy. Si faltan varios días, salen de a uno."]
      ])),
      ...siHay("ventas-dia", paso("Ventas del día", [
        ["Tabla", "La ven todos. Cada prenda vendida en el día: a qué hora, en qué tiquete, quién la vendió, con qué se pagó el tiquete (efectivo, transferencia, tarjeta o varias), cuántas y por cuánto (ya con su parte del descuento). No sale lo que el cliente devolvió; las ventas eliminadas salen tachadas, con quién las quitó, cuándo y por qué, y no suman. Abajo, cuántas prendas se vendieron en total."],
        ["Filas de color", "Son del mismo tiquete: si en una venta se llevaron varias prendas, todas salen seguidas y con el mismo color. El color solo cambia (azul o naranja) para separar un tiquete del siguiente. Sin color: el tiquete lleva una sola prenda."],
        ["Turnos", "Las prendas salen agrupadas por turno: lo que va de un cierre de caja al siguiente. Cada turno tiene una fila gris con quién tenía la caja, el número del cierre, de qué hora a qué hora, cuántas prendas y por cuánto. Los turnos que cerraron sin vender también salen, en 0. Lo vendido después del último cierre sale en «Sin cerrar»."],
        ["🗑️ Eliminar", "Solo el administrador, y si Alimia se lo activó a tu empresa: para una venta registrada por error. Pide una observación (por qué se elimina). Quita el tiquete completo, las prendas vuelven al inventario y la plata sale de la caja. Para una sola prenda, o si fue un cambio, usa Devoluciones. Sirve para cualquier fecha: se corrige el día en que se vendió y la caja de hoy no cambia. Si ese turno ya se había cerrado, dice cuánto se eliminó después."],
        ["Día", "Llega en hoy. Escoge otro día para ver lo que pasó ese día. Se ve un día a la vez."],
        ["Buscar por prenda", "Escanea la etiqueta o escribe el nombre (ej. Pantalón) y verás cada referencia con el total que se vendió entre todos sus colores y tallas. Tócala para desplegar sus ventas una por una: fecha, color, talla, tiquete, quién la vendió y cuántas. «Desde» y «Hasta» son opcionales: sin fechas busca en todas; con las dos (o una sola), solo en esos días. No cuenta lo devuelto ni las ventas eliminadas."],
        ["Imprimir", "Imprime en el rollo de la impresora POS las prendas del día escogido."]
      ])),
      ...siHay("ingresadas", paso("Prendas ingresadas", [
        ["Quién la ve", "Los administradores y quien tenga «Puede ver el inventario» en su usuario."],
        ["Desde · Hasta", "Llega en hoy. Escoge otras fechas para ver lo que llegó esos días. La más reciente sale primero."],
        ["Tipo", "Nueva: se creó con «Prenda nueva». Existente: llegaron más de una que ya tenías. Corrección: se quitaron unidades (en negativo) o se ajustó la cantidad. No salen las devoluciones de clientes."],
        ["Corregir", "Si registraste algo dos veces, tócalo en la fila que sobra: abre la ventana con las unidades que entraron ya escritas; cámbialas si sobran menos y pulsa Eliminar. Se restan del inventario y aquí queda una fila «Corrección». La fila original no se borra."]
      ])),
      ...siHay("inventario", paso("Inventario", [
        ["Quién la ve", "Los administradores y quien tenga «Puede ver el inventario» en su usuario (Administración › Usuarios)."],
        ["Buscar · Categoría · Talla · Color · Solo las que se acaban", "Filtra la tabla. Los totales de abajo son de lo que se ve: escoge un color para saber cuántas tienes de él."],
        ["Categorías desplegables", "Cada fila es una categoría con cuántas prendas hay de ella (ej. Pantalones: 30). Tócala para desplegar sus prendas con cada color y talla; otro toque la recoge. Abajo, junto a los totales, el total de prendas. Cambia con el filtro."],
        ["Títulos de las columnas", "Ordenan la tabla; otro toque invierte el orden."],
        ["+ Sumar", "Llegaron más de esa prenda: escribe cuántas (y su costo, si lo sabes) y se suman a la misma fila, con su mismo código. Escoge si imprimes una etiqueta por cada una, una sola o ninguna."],
        ["✏️", "Cambia el nombre, el color (de la lista de Entrada › Colores), la talla, la categoría, el precio o el costo de la prenda. Las existencias cambian solas con ventas y entradas."],
        ["Total costo · Total venta", "Total costo: lo que invertiste en lo que hay (cantidad × costo). Total venta: lo que esperas recibir al venderlo (cantidad × precio). Abajo, el total de todo lo que se ve."],
        ["Cantidad actual (solo el administrador)", "Si no cuadra con lo que tienes (ej. dice 10 y son 5, o dice 5 y son 15), toca el número, escribe cuántas hay de verdad y da Enter. La diferencia queda como ajuste, con tu nombre."],
        ["🗑️ · Quitar unidades", "Si registraste de más (ej. 11 y eran 10), escribe cuántas sobran y se restan de «Cantidad actual». Queda como ajuste, con tu nombre."],
        ["🗑️ · Eliminar toda la prenda", "Sale del inventario y ya no se puede vender, pero sus ventas pasadas se conservan. Si no le quedan unidades, es la única opción."],
        ["Eliminar marcadas", "Elimina varias prendas a la vez: marca sus casillas (la del encabezado marca su categoría; «Marcar todas», todas las categorías) y tócalo. Salen con todas sus unidades; sus ventas pasadas se conservan."],
        ["Categorías", "Agrega las categorías de tu tienda, cámbiales el nombre o desactiva las que no uses."],
        ["Descargar para Excel", "Baja la tabla tal como se ve, en un archivo que Excel abre directo."],
        ["Imprimir etiquetas", "Primero escoge solo un código por prenda (sirve para todas sus unidades: al vender lo escaneas y pones la cantidad) o una por cada unidad que hay; luego, de las que marcaste en la tabla o de todas las del inventario. Para un grupo (ej. Camisas talla S), filtra la tabla, toca «Marcar todas» y escoge «Solo las que marqué». Salen una por etiqueta en el rollo de la impresora POS, o todas juntas en hojas carta para recortar."]
      ], "En «Cantidad actual», en rojo = agotada. «Solo las que se acaban» muestra las que tienen 5 o menos.")),
      ...siHay("consultar", paso("Consultar", [
        ["Consultar", "Escanea una prenda para ver su precio y cuántas quedan, sin cambiar nada. Si tiene colores, en la misma fila ves un círculo de cada color (de esa misma talla) con cuántas hay arriba, y «Quedan» es la suma de todos los colores. Desde ahí puedes reimprimir su etiqueta."]
      ])),
      ...siHay("resumen", paso("Resumen", [
        ["Resumen", "Solo el administrador: cuánto se ha vendido entre dos fechas y las ventas de los últimos días en barras. Los vendedores no ven esta pestaña."],
        ["Resumen · Desde · Hasta", "Las fechas de arriba mandan en «Vendido» (cuánto se vendió en total) y, más abajo, en quién vende más (en pesos, de mayor a menor: el primero va ganando) y lo más vendido (prendas), entre las dos fechas. Llegan en hoy; para otro día, pon la misma fecha en las dos, o escoge un rango: un mes (del 1 al 30), varios meses o todo el año (del 1 de enero a hoy). Las ventas eliminadas y lo devuelto no cuentan."],
        ["Resumen · Prendas por comprar", "Lo que hay que volver a comprar, con lo que hay ahora (no depende de las fechas). Barra roja y llena: ya se agotó. Amarilla: quedan 5 o menos; entre más llena, menos quedan. Primero salen las agotadas; con más de 6, pasa de página abajo."]
      ])),
      ...siHay("metas", paso("Meta de vendedores", [
        ["Meta de vendedores", "Solo el administrador. En Venta local y en Venta promoción, «+ Agregar meta» pone una fila: desde cuántas prendas en un día y cuánto gana el vendedor por cada prenda desde ahí. Puedes poner varias (1, 20, 30…): cada prenda se paga al valor de la meta en la que cae, hasta llegar a la siguiente. Ejemplo: con 1 → $500 y 20 → $2.000, un día de 25 prendas gana 19 × $500 + 6 × $2.000. 🗑️ quita una fila. Con más de 3 metas se ven de a 3: pasa de página con las flechas de abajo. Pulsa «Guardar metas»: quedan configuradas hasta que las cambies. Una sección sin metas no da comisión."]
      ])),
      ...siHay("ventas-vendedor", paso("Ventas por vendedor", [
        ["Ventas por vendedor · Desde · Hasta", "La ven todos los del Punto de venta (Resumen y Meta de vendedores, solo el administrador). Las dos fechas llegan en hoy: lo que pasa en el día. Para otro día, pon la misma fecha en las dos; para pagar la comisión, escoge el periodo (por ejemplo del 1 de enero al 31 de diciembre). Se consulta un año a la vez: las dos fechas deben ser del mismo año. Las metas siempre se revisan día por día y, con varios días, se suman."],
        ["Ventas por vendedor · tabla", "Las metas son por día. Solo salen los vendedores con perfil Consulta o Administrador; la cuenta de local que usan los empleados para registrar las ventas no. En Venta local y en Venta promoción ves una columna por cada meta con las prendas que se le pagaron a ese valor y lo que suman. Las prendas cuentan según la sección que tenía cada una al cobrarla. Al final, «Total comisión»: lo que ganó sumando todas las metas (no es el valor de las prendas). Las prendas devueltas no cuentan."]
      ])),
      encabezado
    ]),

    "opcion:administracion": guia([
      paso("Empresas (solo Desarrollador)", [
        ["+ Nueva empresa", "Crea una empresa cliente con su tipo de sistema, su tipo de negocio (con qué categorías arranca) y su primer administrador. Te muestra la contraseña temporal del administrador para entregarla en persona; él crea a los demás usuarios."],
        ["Tipo de sistema", "Sistema POS: solo el Punto de venta, con las vistas que marques abajo. Sistema completo: enciendes las opciones del menú que tendrá. Lo apagado no lo ve nadie de la empresa, ni su administrador."],
        ["Vistas del Punto de venta", "Marca lo que tiene esa empresa: Entrada, Caja, Ventas del día, Inventario… Vender siempre va. Lo apagado no lo ve nadie de ella, pero sus datos se conservan: al encenderlo otra vez, todo sigue ahí. Salen con Sistema POS o si el completo tiene el Punto de venta. Las vistas nuevas de Alimia llegan aquí apagadas en las empresas que ya existen."],
        ["Puede eliminar ventas", "Márcalo para que el administrador de esa empresa pueda eliminar ventas en Punto de venta › Ventas del día. Viene apagado. Tú siempre puedes al entrar a la empresa."],
        ["Membresía", "Cada empresa dice cuándo se registró, cuántos meses lleva y hasta qué día está pagada. Desde 5 días antes sale «Vence en…» aquí y un aviso a su administrador. Al día siguiente de esa fecha se bloquea sola: todos los de la empresa ven un letrero que dice que se cumplió el mes y que deben pagar. No se borra nada, y tú puedes seguir entrando."],
        ["Renovar", "Púlsalo cuando te paguen: la deja activa hasta el mismo día del mes siguiente y, si estaba bloqueada, entran de inmediato. Si se atrasó más de un mes, queda hasta su próximo día de corte. Cada renovación queda en la auditoría. Para corregir la fecha, dar más días o quitar el vencimiento (fecha vacía), usa «Editar»."],
        ["✏️ Editar", "Cambia el nombre, el NIT, la fecha de la membresía, el tipo de sistema, sus opciones, las vistas de su Punto de venta y si puede eliminar ventas."],
        ["Entrar", "Pasa tu sesión a esa empresa para darle soporte: desde ahí ves y cambias solo sus datos. Queda en su auditoría."],
        ["Suspender / Reactivar", "Suspender impide que alguien de la empresa entre y cierra sus sesiones; no borra nada. Reactivar le devuelve el acceso."],
        ["🗑️ Eliminar", "Borra la empresa con todos sus datos (usuarios, ventas, caja, inventario). No se puede deshacer: úsalo con las empresas de prueba; a un cliente real, mejor suspenderlo. No sale en la empresa en la que estás."]
      ], "Tu panel general (sin empresa) tiene Empresas, Configuraciones generales, Temporadas del login y Auditoría. Dentro de una empresa ves lo de ella; para volver, en el menú de tu cuenta pulsa «Volver a mis empresas»."),
      paso("Solicitudes de seguridad", [
        ["Ver también las resueltas", "Muestra el historial, no solo las pendientes."],
        ["Aprobar", "Primero llama a la persona y verifica que sea ella. Según la solicitud, genera una contraseña temporal o reinicia sus métodos."],
        ["Rechazar", "Cierra la solicitud sin cambios y le avisa a la persona."]
      ]),
      paso("Usuarios", [
        ["Accesos por perfil", "Elige qué opciones del menú ve y usa cada perfil por debajo de Administrador, entre las que tiene la empresa. Aplica a todas las personas con ese rol. Administrador y Desarrollador ven todas las de la empresa."],
        ["¿Cómo entra a Alimia?", "Con su cédula: una persona con su contraseña. Cuenta del local (si la empresa tiene Punto de venta): la usan los empleados cuando no está el administrador; entra con el código del local (solo números) y la contraseña, no puede ser Administrador y no sale en «¿Quién vendió?». No entra: solo queda registrado para escogerlo en «¿Quién vendió?»; no tiene contraseña ni rol. Si después necesita entrar, edítalo y cámbialo: te muestra su contraseña temporal."],
        ["+ Nuevo usuario", "Crea una persona con su cargo y su rol (y su área de trabajo y el permiso de compras, si la empresa tiene Asistencia y Registro; en un Sistema POS no salen). «Puede ver el inventario» le abre la pestaña Inventario del Punto de venta, con costos y existencias. Con «Usa doble factor» decides si entra también con el código de una app autenticadora (los administradores lo usan siempre). Te muestra una contraseña temporal para entregarle en persona."],
        ["Desbloquear", "Quita el bloqueo por intentos fallidos."],
        ["Acciones › Editar datos", "Cambia nombres, cédula, teléfono, correo, cargo, rol o área de trabajo (los administradores no llevan área). Si cambias el rol, se cierran sus sesiones."],
        ["Acciones › Asignar clave temporal", "Genera una contraseña nueva que deberá cambiar al entrar."],
        ["Acciones › Reiniciar métodos", "Borra su app autenticadora y sus passkeys para que las configure de nuevo."],
        ["Acciones › Desactivar / Activar", "Desactivar impide que entre y cierra sus sesiones; activar le devuelve el acceso."]
      ], "Solo gestionas a usuarios de un nivel inferior al tuyo."),
      paso("Sedes, áreas y cargos", [
        ["+ Nueva sede · ✏️ · 🗑️", "Crea, renombra o desactiva un lugar de trabajo (Restaurante, Fábrica…). Cada sede sale como un recuadro en el plano de Asistencia. No se desactiva si tiene áreas."],
        ["+ Nueva área", "Agrega un área a esa sede (Salón, Horno…) y elige su dibujo en el plano: mostrador, cocina, mesas, mesa de trabajo, asador, banda, estantes o genérica. La muestra enseña cómo se verá."],
        ["✏️ · 🗑️ del área", "Cambia su nombre, sede o dibujo, o la desactiva (no deja si alguien trabaja ahí: cámbiale el área en Usuarios)."],
        ["+ Nuevo cargo · ✏️ · 🗑️", "Crea, edita o desactiva lo que hace cada persona (mesero, cajero, operario…). No se desactiva si alguien lo tiene."]
      ], "Crea solo lo que la empresa usa (por ejemplo, solo el restaurante o las dos sedes). Lo de aquí aparece solo en el plano y en el formulario de usuarios."),
      paso("Configuración, temporadas y auditoría", [
        ["Configuraciones generales · Guardar", "Solo Desarrollador: cambia un parámetro de seguridad."],
        ["Temporadas del login", "Solo Desarrollador: «Nueva temporada», ✏️ editar y 🗑️ eliminar la imagen del login por época del año."],
        ["Auditoría · ‹ ›", "Historial de ingresos y cambios sensibles, página por página."]
      ]),
      encabezado
    ])
  });
})();
