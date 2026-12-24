# SignalStore on Kubernetes

You need a cluster with Kubernetes 1.30 or later and a default storage class, `kubectl` and `helm`.

The cluster must find the image. A cluster on your computer that shares the images of Docker already sees `signalstore:local`. For any other cluster, push the image to your registry and write its name in `values.yaml`.

Choose the password and the token in `secrets.yaml`; the password is there twice. Then, from this folder:

```sh
kubectl create namespace signalstore
kubectl apply -n signalstore -f secrets.yaml -f postgres.yaml
kubectl rollout status -n signalstore statefulset/postgres
helm install signalstore ../../deploy/helm/signalstore -n signalstore -f values.yaml --wait
kubectl create configmap home-app -n signalstore --from-file=../app/write-the-home.sh
kubectl apply -n signalstore -f app.yaml
```

Reach the page from your computer, then open http://localhost:8080, write the token and choose the space `home`:

```sh
kubectl port-forward -n signalstore service/signalstore 8080:80
```

Your own service, in the same namespace, reaches SignalStore at `http://signalstore`, and at `dns:///signalstore-grpc:8081` for gRPC. From another namespace the names are `signalstore.signalstore` and `signalstore-grpc.signalstore`.

- **More replicas:** change `replicas` in `values.yaml` and run `helm upgrade` with the same arguments as `helm install`.
- **Without Helm in the cluster:** `helm template signalstore ../../deploy/helm/signalstore -n signalstore -f values.yaml` prints the plain manifests, which `kubectl apply -n signalstore -f -` installs.
- **Your own Postgres:** leave `postgres.yaml` out and change the connection string in `secrets.yaml`. This Postgres is one pod without backups: it is enough to try, not to keep important data.

`kubectl delete namespace signalstore` removes everything, data included.
