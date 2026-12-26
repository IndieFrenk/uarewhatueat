# Aggiorna l'indice di TESTI.docx con Word: indice.ps1 <TESTI.docx> <uscita.pdf> -salva
param($doc,$pdf,[switch]$salva)
$w=New-Object -ComObject Word.Application; $w.Visible=$false; $w.DisplayAlerts=0
try { $d=$w.Documents.Open($doc,$false,(-not $salva)); foreach($t in $d.TablesOfContents){$t.Update()}
 $d.ExportAsFixedFormat($pdf,17); if($salva){$d.Save()}; "pagine " + $d.ComputeStatistics(2); $d.Close([ref]0) } finally { $w.Quit([ref]0) }
