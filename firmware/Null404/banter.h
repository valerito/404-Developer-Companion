#pragma once
// The built-in display font is ASCII. Leave two pixels of margin on each side.
enum Mood {Unplugged,Quiet,Editor,Terminal,Browser,Call,Oracle,Playlist,Branch,
  Canvas,BreakTime,Asleep,Desk,Late,Memory,Heat,Helping,Finished,Broken,Espresso,Curious,MoodCount};
constexpr int Variants=8;
const char* const linesByMood[MoodCount][Variants]={
 {"Esperando USB...","Mi humano esta offline","El cable es mi correa","WiFi busca humano","Sin PC, sin reuniones","Modo gato de bolsillo","USB y hacemos magia","Abre 404 en el PC"},
 {"Actividad desactivada","Hoy no miro, lo juro","Modo ninja activado","Tu secreto esta a salvo","Veo pixeles y ya","Aqui solo ronroneo","Yo a lo mio","Siesta confidencial"},
 {"Solo era un div...","Ponle un console.log","Ese TODO cumple un mes","Falta un punto y coma","Quien centro ese div?","Mi tecla favorita? Tab","CSS me debe una vida","Hoy si le pongo tests"},
 {"sudo dame cafe","Eso compila, seguro","Hay un gato en el PATH","Ese alias lo hice yo","echo miau","Mi casa es ~/","El prompt me parpadea","cd .. y a por agua"},
 {"Otra tab mas?","Leyendo la doc, eh?","Esa cookie era mia","DevTools o de compras?","Ya miraste la consola?","Acepto solo galletas","Tengo 7 vidas y 80 tabs","Un refresh y a rezar"},
 {"Tienes un minutito?","Estabas en mute","Puedo compartir gato?","Esto cabia en un mail","Se me oye ronronear?","Daily de dos horas?","Finge que tomas notas","La camara me engorda"},
 {"Senior Prompt Engineer","Consultando al oraculo","Mi primo es un bot","Prompt con extra de CSS","Mas contexto, humano","Le has dicho por favor?","Dos bots y un gato","Que explique ese regex"},
 {"Lo-fi para compilar","Este bajo da XP moral","Dale al play otra vez","Bailo a 60 FPS","La build pide techno","Temazo en bucle","Mis bigotes van a tempo","Un solo de teclado"},
 {"Que nadie toque main","El blame dice que fui yo","Merge con las dos patas","Commit o acto de fe?","Una rama para trepar","Tienes un stash perdido","PR listo para olfatear","Ese diff da vertigo"},
 {"Dos pixeles a la izq.","Ese azul pide mas gato","Esto va en SVG?","Un poco mas de aire","RGB de mis ojos? Menta","El cliente lo quiere XL","Otra capa sin nombre","Alinea esos bigotes"},
 {"Pausa para cafe","Ve a por agua, humano","Estira esas patitas","Vigilo tu teclado","Me guardas una silla?","Hora de mirar lejos","Oigo la cafetera","Pausa sin culpa"},
 {"Zzz... sin incidencias","Procesando ovillos...","Zzz... RAM de ovejas","Hibernando bigotes","Zzz... cero reuniones","Mis hilos duermen","En espera de caricias","Zzz... modo ahorro"},
 {"Ya es viernes?","Doble clic para cafe","Hoy cazo bugs","El raton se ha movido","Sigo aqui, humano","Me haces hueco?","Un bug salvaje aparece","El escritorio es mio"},
 {"A estas horas, jefe?","Un commit y a dormir","La luna revisa tu PR","Deploy de madrugada?","Ya duerme hasta QA","Noche de teclas","Mis ojos brillan solos","Tu almohada te espera"},
 {"RAM llena. Otra tab?","Me queda un byte","Que pesa ese navegador","Hoy toca soltar lastre","Esa tab se come mi cama","El heap pide vacaciones","Tu RAM pide mas RAM","Cierra algo, por miau"},
 {"CPU caliente. Socorro!","Aqui puedo tostar pan","Compila o despega?","Voy a por hielo","Ese ventilador canta","Sauna de silicio","Sudo hasta en idle","Necesito un disipador"},
 {"Hoy programa la IA","Superviso cada token","La IA pica, yo vigilo","Me esta copiando?","Compilando ideas","A ver que inventa","Turno del copiloto","Calculando el miau"},
 {"Turno listo. Revisalo!","Lee el diff, humano","Hay respuesta!","Tu turno, detective","Ya puedes mirar","La IA pide revision","Listo. Y los tests?","El bot ha vuelto"},
 {"En mi maquina funciona","Houston, hay un bug","Ese rojo no es CSS","Un log, siete vidas","A por la traza","Plan B. Y cafe.","Quien rompio la build?","Ese bug tiene nombre"},
 {"Cafe HTTP 418, gracias.","Ahora si compilo.","Espresso en produccion","Cafeina instalada","Un latte para el gato","Cafe con dos de RAM","Recargando bigotes","Mi taza hace ping"},
 {"Busca mi ficha con BOOT","Mi rango sale en FICHA","Mira mis medallas","Cada 20 XP, un nivel","Un foco vale 10 XP","Un commit vale 5 XP","La GUIA explica la XP","Misiones en LOGROS"}
};
static_assert(sizeof(linesByMood)/sizeof(linesByMood[0])==MoodCount,"mood count");

// Independent bags keep their place when the foreground program changes.
const char *drawLine(Mood mood){
  static uint8_t bag[MoodCount]={},previous[MoodCount]={};
  uint8_t &bits=bag[mood];
  if(!bits)bits=0xff;
  int i=esp_random()%Variants;
  while(!(bits&(1u<<i)) || (bits==0xff && previous[mood]==i+1))i=(i+1)%Variants;
  bits&=~(1u<<i);previous[mood]=i+1;
  return linesByMood[mood][i];
}
const char *petLine(Mood mood){
  static Mood last=MoodCount;
  static uint32_t since=0;
  static const char *line="";
  if(mood!=last || now-since>=8500){
    last=mood;since=now;line=drawLine(mood);
  }
  return line;
}
