#!/usr/bin/env bash
# Build a networkless guest. Its only persistent volume is a fresh, unmounted image file.
set -euo pipefail
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
root=$tmp/root
mkdir -p "$root"/{app,bin,dev,etc,lib,proc,sys,tmp,root,state}
dotnet publish build/AutonomousPilot -c Release -r linux-x64 --self-contained true -o "$tmp/out"
cp -L "$tmp/out"/{AutonomousPilot,*.dll,*.json,*.so*} "$root/app"
cp /bin/busybox "$root/bin"
cp build/reboot/init.sh "$root/init"
chmod +x "$root/init"
touch "$root/rehearsal-guest"
echo 'root:x:0:0:root:/root:/bin/sh' > "$root/etc/passwd"
# Native dependencies of the .NET runtime, including libraries loaded via dlopen.
libs=/usr/lib/x86_64-linux-gnu
native=("$libs"/{libssl.so.3,libcrypto.so.3,libstdc++.so.6,libgcc_s.so.1,libz.so.1})
cp -L --parents "${native[@]}" "$root"
ldd "$root/app/AutonomousPilot" "$root/app/libcoreclr.so" "${native[@]}" |
    awk '$2=="=>" && $3~/^\// {print $3} $1~/^\// && $1!~/:$/ {print $1}' |
    sort -u | xargs cp -L --parents -t "$root"

kernel=$(ls /boot/vmlinuz-*-generic | sort -V | tail -1)
sudo cat "$kernel" > "$tmp/kernel"
for driver in virtio_pci virtio_blk ext4; do
    modprobe --show-depends -S "${kernel#/boot/vmlinuz-}" "$driver"
done | awk '$1=="insmod" && !seen[$2]++ {print $2}' | while read -r module; do
    dest=/lib/$(basename "${module%%.ko*}").ko
    case "$module" in
        *.zst) zstd -dc "$module" ;;
        *.xz) xz -dc "$module" ;;
        *) cat "$module" ;;
    esac > "$root$dest"
    echo "$dest"
done > "$root/drivers"
(cd "$root" && find . -print0 | cpio --null -o --format=newc | gzip -1) > "$tmp/initrd"
truncate -s 64M "$tmp/tasks.img"
mkfs.ext4 -q -F "$tmp/tasks.img"
accel=(-accel tcg -cpu max)
if [[ -w /dev/kvm ]]; then accel=(-accel kvm -cpu host); fi
timeout 10m qemu-system-x86_64 "${accel[@]}" -m 2048 -smp 2 -nographic -monitor none -nic none \
    -kernel "$tmp/kernel" -initrd "$tmp/initrd" -append 'console=ttyS0 quiet simpleagent.rehearsal=1 panic=0' \
    -drive "file=$tmp/tasks.img,format=raw,if=virtio" | tee "$tmp/serial"
grep -q 'Worker interrupted on first boot' "$tmp/serial"
grep -q 'Queue recovery verified on new boot' "$tmp/serial"
test "$(grep 'Rehearsal boot ' "$tmp/serial" | sort -u | wc -l)" = 2
