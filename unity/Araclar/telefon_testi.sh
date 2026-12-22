#!/bin/bash
# Derlenen APK'yi sanal Android'de acar, dokunarak oynar, goruntu ve gunluk toplar.
P=com.ceyo.ceyobeam; O=telefon; mkdir -p $O
adb wait-for-device; adb logcat -G 16M; adb logcat -c; adb shell settings put system accelerometer_rotation 0
sleep 40; adb shell input keyevent 82; adb shell settings put global window_animation_scale 0
adb install -r "$1" > $O/kurulum.txt 2>&1; cat $O/kurulum.txt
adb shell monkey -p $P -c android.intent.category.LAUNCHER 1 > /dev/null 2>&1
cek() { adb exec-out screencap -p > $O/$1.png; echo "$1 $(stat -c %s $O/$1.png) pid=$(adb shell pidof $P)"; }
for i in $(seq 1 12); do sleep 15; cek acilis; adb logcat -d -s Unity | grep -q CEYOBEAM_HAZIR && break; done
S=$(adb shell wm size | grep -oE '[0-9]+x[0-9]+' | tail -1); A=${S%x*}; B=${S#*x}; W=$((A>B?A:B)); H=$((A>B?B:A)); echo "ekran $W x $H"
# oransal yerler (720 yukseklik olcegi)
X() { echo $((W/2 + ($1)*H/720)); }; Y() { echo $((($1)*H/720)); }; XR() { echo $((W - ($1)*H/720)); }
sleep 20; cek 1_menu
son() { adb logcat -d -s Unity | grep 'CEYOBEAM durum' | tail -1; }
for i in 1 2 3 4 5 6; do adb shell input swipe $(X -310) $(Y 230) $(X -310) $(Y 230) 700; sleep 10; son | grep -q 'menu=False' && break; done; cek 2_oyun; son
adb shell input swipe $(XR 109) $(Y 580) $(XR 109) $(Y 580) 40000; cek 3_gaz; son
adb shell input swipe $((117*H/720)) $(Y 600) $((117*H/720)) $(Y 600) 9000; cek 4_sol
adb shell input swipe $(XR 84) $(Y 146) $(XR 84) $(Y 146) 700; sleep 8; cek 5_kamera; son
adb shell input swipe $(XR 214) $(Y 78) $(XR 214) $(Y 78) 700; sleep 8; cek 6_sifirla
adb shell input swipe $(XR 84) $(Y 78) $(XR 84) $(Y 78) 700; sleep 8; cek 7_menu
# iki parmak ayni anda: menuden don, gaz + sag ok basili tut (ham dokunma olaylari)
adb shell input swipe $(X -310) $(Y 230) $(X -310) $(Y 230) 700; sleep 6
adb root > /dev/null 2>&1; sleep 4; adb wait-for-device
DV=$(adb shell getevent -pl 2>/dev/null | awk '/add device/{d=$4} /ABS_MT_POSITION_X/{print d; exit}' | tr -d '\r'); RO=$(adb shell dumpsys input | grep -oE 'SurfaceOrientation: [0-9]' | head -1 | grep -oE '[0-9]$'); echo "dokunmatik $DV yon $RO"
ham() { if [ "$RO" = 3 ]; then echo $(( $2*32767/H )) $(( (W-$1)*32767/W )); else echo $(( (H-$2)*32767/H )) $(( $1*32767/W )); fi; }
read AX AY <<< "$(ham $(XR 109) $(Y 580))"; read BX BY <<< "$(ham $((306*H/720)) $(Y 600))"; E="sendevent $DV"
adb shell "$E 3 47 0; $E 3 57 11; $E 3 53 $AX; $E 3 54 $AY; $E 1 330 1; $E 0 0 0; sleep 3; $E 3 47 1; $E 3 57 12; $E 3 53 $BX; $E 3 54 $BY; $E 0 0 0"
sleep 14; cek 8_iki_parmak; son; adb shell "$E 3 47 1; $E 3 57 4294967295; $E 3 47 0; $E 3 57 4294967295; $E 1 330 0; $E 0 0 0"
adb logcat -d -s Unity | grep "CEYOBEAM durum" | grep "gazB=1.0" | grep -q "dir=1.0" && echo "IKI PARMAK: CALISIYOR" | tee $O/iki_parmak.txt || echo "IKI PARMAK: DOGRULANAMADI" | tee $O/iki_parmak.txt
adb logcat -d -s Unity | grep "CEYOBEAM durum" | sed "s/.*CEYOBEAM durum //" > $O/durum.txt; tail -40 $O/durum.txt
adb logcat -d -s Unity ActivityManager AndroidRuntime libc DEBUG > $O/logcat.txt; adb logcat -d -b crash > $O/cokme.txt; grep -E 'Exception|FATAL|SIG|CEYOBEAM' $O/logcat.txt | head -30
grep -q "menu=False" $O/durum.txt && echo "DOKUNMA: MENU GECILDI" || { echo "DOKUNMA: CALISMADI"; HATA=1; }
EN=$(grep -oE "hiz=[0-9]+" $O/durum.txt | cut -d= -f2 | sort -n | tail -1); echo "EN YUKSEK HIZ: $EN km/s"; [ "${EN:-0}" -ge 5 ] || HATA=1
[ -z "$HATA" ] || { echo "TELEFON: DOKUNMA HATASI" | tee $O/sonuc.txt; exit 1; }
if adb shell pidof $P > /dev/null; then echo "TELEFON: CALISIYOR" | tee $O/sonuc.txt; else echo "TELEFON: COKTU" | tee $O/sonuc.txt; exit 1; fi
