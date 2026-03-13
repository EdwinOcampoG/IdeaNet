function llenar(t) 
{
n = t.length;
for (let i = 0; i <= n; i++)
{
  t = '0' + t;
}
return t;

}

function texto(k) {
  var nombres = "";
  //for (let i = 0; i < document.getElementById('anexo'+k).files.length; i++)
  //{
  nombres = nombres + document.getElementById('anexo'+k).files[0].name + "<br>";
  //}
  document.getElementById('nomarch'+k).innerHTML = nombres;
  if (k==2) {
    
    if (document.getElementById('anexo1').files[0].name == document.getElementById('anexo2').files[0].name)
    {
      alert("Los dos anexos no pueden ser el mismo archivo (no pueden tener el mismo nombre)");
      document.getElementById('anexo2').value = '';
      document.getElementById('nomarch2').innerHTML = '';
    }
  }
}

function cliente() {
    fetch('cliente.asp?id=' + llenar(document.getElementById('idconvenio').value)).then((resp) => resp.text()).then(function(data) {
		x = data;
		y = x.split("*");
    document.getElementById('nit').value = y[0];
    document.getElementById('nombre').value = y[1];
    document.getElementById('Convenio').value = y[2];
    });


    var num = document.getElementById('tabdet').getElementsByTagName('tr').length - 1;

    if (num != 0) {
    for(let i=num; i>=1; i--){
      document.getElementById('tabdet').deleteRow(i);
        }
    }

    document.getElementById('valor').value = 0;
    encargos();
}

function solocliente() {
  fetch('solocliente.asp?id=' + (document.getElementById('nitconsigna').value)).then((resp) => resp.text()).then(function(data) {
  x = data;
  
  y = x.split("*");
  document.getElementById('nomconsigna').value = y[1];
  });


}

function fondo(f) {
  if (document.getElementById("val"+(f)).value == 0) {
      document.getElementById("fila"+f).bgColor = "#ffffff";
      document.getElementById("fila"+f).style="color: #000000;";
      document.getElementById("contra"+f).style="color: #000000;background-color:#d1d1d1;";
      document.getElementById("enca"+f).style="color: #000000;background-color:#d1d1d1;";
      document.getElementById("cuenta"+f).style="color: #000000;background-color:#d1d1d1;;";
  }  else  {
      document.getElementById("fila"+f).bgColor = "#217137";
      document.getElementById("fila"+f).style="color: #ffffff;"
      document.getElementById("contra"+f).style="color: #ffffff;background-color:#217137;";
      document.getElementById("enca"+f).style="color: #ffffff;background-color:#217137;";
      document.getElementById("cuenta"+f).style="color: #ffffff;background-color:#217137;";
  }
}

function encargos() {

  //var num = document.getElementById('tabdet').getElementsByTagName('tr').length - 1;
    //if (num == 0) {
    fetch('idconvenio.asp?id=' + llenar(document.getElementById('idconvenio').value)).then((resp) => resp.text()).then(function(data) {
		x = data;
    var Tbl = document.getElementById("tabdet");
    var hilera ;
    var celda ;
    var textoCelda;
    var cont = 0;
    const myArray = x.split("<br>");
    const recorreArray = (arr) => {
    for(let i=0; i<=arr.length-2; i++){
    const uno = arr[i].split('*');
    //aqui va la creacion de la tabla
    hilera = document.createElement("tr");
    hilera.id = "fila"+i;
    hilera.className= "intexto";
    celda = document.createElement("td");
    celda.style.textAlign="center";
    textoCelda = document.createTextNode(i);
    textoCelda.className = "intexto";
    
    celda.appendChild(textoCelda);
    hilera.appendChild(celda);

    //for(let j=0; j<=uno.length-1; j++){
      celda = document.createElement("td");
      //celda.className= "intexto";
      //textoCelda = document.createTextNode(uno[j]);
      textoCelda = document.createElement('input');
      textoCelda.type = "number";
      textoCelda.id = "contra"+cont;
      textoCelda.name = "contra"+cont;
      textoCelda.className = "intexto";
      textoCelda.size = 12;
      textoCelda.max = "99999999999";
      textoCelda.maxLength = 12;
      textoCelda.value = uno[0];
      textoCelda.readOnly = true;

      textoCelda.style = "background-color:#d1d1d1;"
      celda.appendChild(textoCelda);
      hilera.appendChild(celda);

      celda = document.createElement("td");
      textoCelda = document.createElement('input');
      textoCelda.type = "text";
      textoCelda.id = "enca"+cont;
      textoCelda.name = "enca"+cont;
      textoCelda.className = "intexto";
      textoCelda.value = uno[1].replace('&#193;','Á').replace('&#205;','Í').replace('&#220;','Ü').replace('&#203;','Ó').replace('&#211;','Ó').replace('&#209;','Ñ').replace('&#170;','ª').replace('&#186;','ª').replace('&#201;','É');
      textoCelda.readOnly = true;

      textoCelda.size = 60;
      textoCelda.style = "background-color:#d1d1d1;"
      celda.appendChild(textoCelda);
      hilera.appendChild(celda);

      celda = document.createElement("td");
      textoCelda = document.createElement('input');
      textoCelda.type = "number";
      textoCelda.id = "cuenta"+cont;
      textoCelda.name = "cuenta"+cont;
      textoCelda.className = "intexto";
      textoCelda.max = "99999999999";
      textoCelda.maxLength = 14;
      textoCelda.value = uno[2];
      textoCelda.readOnly = true;
    
      textoCelda.style = "background-color:#d1d1d1;"
      celda.appendChild(textoCelda);
      hilera.appendChild(celda);

      document.getElementById('mensajeError').innerText = "";

   // }
    celda = document.createElement("td");
    //textoCelda = document.createTextNode("<input onchange='fondo(i)' value=type='number' id='valor' name='valor' class='intexto'  max='99999999999' maxlength='12' >");
    textoCelda = document.createElement('input');
    textoCelda.type = "number";
    textoCelda.id = "val"+cont;
    textoCelda.name = "val"+cont;
    textoCelda.className = "intexto";
    textoCelda.max = "99999999999";
    textoCelda.maxLength = 12;
    textoCelda.value = 0;
    textoCelda.setAttribute('onchange', "fondo("+(i)+")");
    celda.appendChild(textoCelda);
    hilera.appendChild(celda);
    Tbl.appendChild(hilera);
    cont = cont + 1;
    }}
    recorreArray(myArray);
    });
 // } else {
// document.getElementById('mensajeError').innerText = "Ya fueron cargados los encargos de este contrato";
 //   }
}



function validar()
{

  const valor = document.getElementById('valor').value;
  const formulario = document.getElementById('forma');
  const mensajeError = document.getElementById('mensajeError');
  var num = document.getElementById('tabdet').getElementsByTagName('tr').length - 1;

  if (valor != 0){

    suma = 0;
    for(let i=0; i<=num-1; i++){
      suma = suma + Number(document.getElementById('val'+i).value);
    }
    if ((valor == suma) && (valor!=0) && (suma!=0)){
      //document.getElementById("forma").submit();
    } 
    else 
    {
      mensajeError.innerText = "El valor reportado por el convenio ($" + valor + ") no coincide con la suma de valores a distribuir entre los encargos ($"+ suma+").\nO no se han ingresado los valores.\nHay una diferencia de $" + (valor-suma)+"\nPor favor revise los valores ingresados";
      return ;
    }
  }

  if (num==0)  {
      mensajeError.innerText = 'No se han cargado los encargos.';
      return ;
  }

  if (valor==0)     {
    mensajeError.innerText = 'el valor no puede ser cero (0).';
    return ;
  }  
   
  if (document.getElementById('anexo1').files.length == 0) {
    mensajeError.innerText = 'No se ha cargado el anexo de Confirmación';
    return ;
  }

  if (document.getElementById('anexo2').files.length == 0) {
    mensajeError.innerText = 'No se ha cargado el anexo de Soporte';
    return;
  }
alert("Inicia el proceso para guardar la información, presione aceptar y espere un momento a que finalice el proceso");  
// Si todo está correcto, se puede proceder a enviar el formulario o hacer alguna otra acción
mensajeError.innerText = '';
// alert('Formulario enviado con éxito!');
formulario.submit(); // Descomentar esta línea para permitir el envío del formulario
//alert('Formulario enviado con éxito!');
}

function ExportToExcel(type, fn, dl) {
  const fecha = new Date();
  var elt = document.getElementById('tabla');
  var wb = XLSX.utils.table_to_book(elt, { sheet: "sheet1" });
  //var wb = XLSX.utils.table_to_book(elt, { sheet: "sheet1" });
  
  return dl ?
      XLSX.write(wb, { bookType: type, bookSST: true, type: 'base64' }) :
      XLSX.writeFile(wb, ('Solicitudes Ingreso convenios ' + fn + ' ' + fecha.getDate() + '-' + fecha.getMonth() + '-' + fecha.getFullYear() + '  ' + fecha.getHours() + '-' + fecha.getMinutes() +'.'+(type || 'xlsx')));
}

function validarprevio()
{  document.getElementById("enviar").disabled = true;
  document.getElementById("enviar").hidden = true;


  const mensajeError = document.getElementById('mensajeError');
  mensajeError.innerText = "entro validar previo"; 

  for (let i = 1; i <= 300000; i++) {
    console.log(i);
  }
  mensajeError.innerText = mensajeError.innerText + "despues sleep";
  validar();
  document.getElementById("enviar").disabled = false;
  document.getElementById("enviar").hidden = false;
}
