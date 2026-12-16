#!/bin/bash
cd "$(dirname "$0")" || exit 1
/usr/bin/python3 -IB "组件/manage.py" stable || exit 1
