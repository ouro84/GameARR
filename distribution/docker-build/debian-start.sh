echo "Debian Build Dev bootstrap..."

export TEST_OUTPUT=/data/output

mkdir ${TEST_OUTPUT}

mkdir /data/temp

cp -rf /data/build/debian.sh /data/temp
cp -rf /data/build/debian /data/temp
cp -rf /data/gamearr_bin /data/temp/gamearr_bin

cd /data/temp

ls -al .

fromdos debian.sh
sh debian.sh
