# Fotografa telas do app no Android, esperando cada uma terminar de abrir. Roda dentro do aparelho, com o app de Debug:
#
#   adb push tools/fotografar-android.sh /data/local/tmp/
#   adb shell "sh /data/local/tmp/fotografar-android.sh Light 3000 'component?id=switch' 'component?id=card&variant=card.custom'"
#   adb pull /data/local/tmp/fotos
#
# Os dois primeiros valores são o tema e a altura da tela: 2400 é a normal do Pixel 7, e 3000 mostra um componente inteiro.
# As aspas por fora são necessárias: sem elas, o aparelho corta a rota no "&".
tema=$1; altura=$2; shift 2
tela=tech.azincourt.componentvault/crc64887582f37421d2a6.MainActivity
pasta=/data/local/tmp/fotos
rm -rf $pasta; mkdir -p $pasta

abre() {
  logcat -c
  am start -n $tela --es theme $tema --es start "$1" >/dev/null 2>&1
  n=0
  while [ $n -lt 50 ]; do
    logcat -d -s CVDEV | grep -qF "ready $1" && return 0
    sleep 0.25; n=$((n + 1))
  done
  return 1
}

am broadcast -a android.intent.action.CLOSE_SYSTEM_DIALOGS >/dev/null
wm size 1080x$altura; sleep 2
i=0
for rota in "$@"; do
  i=$((i + 1))
  # Com o app fechado, a primeira tela demora mais que a espera no Debug: a segunda tentativa já o acha aberto.
  abre "$rota" || abre "$rota" || echo "NÃO ABRIU $rota"
  sleep 3.5 # as faixas ainda rolam depois do ready
  screencap -p "$pasta/$(printf %02d $i)-$(echo "$rota" | tr -c 'A-Za-z0-9.=\n-' '_').png"
done
wm size reset
echo "$i telas em $pasta"
