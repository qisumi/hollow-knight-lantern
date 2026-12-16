#!/bin/bash
cd "$(dirname "$0")" || exit 1
/usr/bin/python3 -IB "组件/manage.py" benches || exit 1
