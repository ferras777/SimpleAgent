#!/bin/busybox sh
[ "$$" = 1 ] && [ -f /rehearsal-guest ] || exit 1
set -eu
export PATH=/bin HOME=/root DOTNET_EnableDiagnostics=0 DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
/bin/busybox --install -s /bin
mount -t proc proc /proc
grep -Fq 'simpleagent.rehearsal=1' /proc/cmdline || exit 1
trap 'echo "Rehearsal failed"; poweroff -f' EXIT
mount -t sysfs sysfs /sys
mount -t devtmpfs devtmpfs /dev
mkdir -p /dev/shm
mount -t tmpfs tmpfs /dev/shm
while read -r driver; do insmod "$driver"; done < /drivers
mount -t ext4 /dev/vda /state
cd /app
boot=$(cat /proc/sys/kernel/random/boot_id)
echo "Rehearsal boot $boot"
if [ ! -e /state/boot ]; then
    echo "$boot" > /state/boot
    code=0
    ./AutonomousPilot --interrupt-fixture /state/test || code=$?
    [ "$code" = 73 ] || exit 1
    sync
    umount /state
    echo "Worker interrupted on first boot"
    reboot -f
else
    [ "$boot" != "$(cat /state/boot)" ] || exit 1
    ./AutonomousPilot --recover-fixture
    umount /state
    echo "Queue recovery verified on new boot"
    poweroff -f
fi
sleep 10
exit 1
