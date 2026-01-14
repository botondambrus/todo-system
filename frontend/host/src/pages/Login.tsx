import { useState } from 'react';
import {
    Flex,
    Box,
    FormControl,
    FormLabel,
    Input,
    Stack,
    Button,
    Heading,
    useToast,
    InputGroup,
    InputRightElement
} from '@chakra-ui/react';
import { ViewIcon, ViewOffIcon } from '@chakra-ui/icons';
import axios from 'axios';
import { useNavigate } from 'react-router-dom';

const Login = () => {
    const [username, setUsername] = useState('');
    const [password, setPassword] = useState('');
    const [isLoading, setIsLoading] = useState(false);
    const [show, setShow] = useState(false);
    const navigate = useNavigate();
    const toast = useToast({ position: 'top' });

    const handleLogin = async () => {
        setIsLoading(true);
        try {
            const res = await axios.post('/api/auth/login', {
                Username: username,
                Password: password
            });

            if (res.data.token) {
                localStorage.setItem('token', res.data.token);
                toast({
                    title: 'Login Successful',
                    status: 'success',
                    duration: 3000,
                    isClosable: true,
                });
                navigate('/');
                window.location.reload();
            }
        } catch (err) {
            toast({
                title: 'Login Failed',
                description: 'Invalid credentials or server error',
                status: 'error',
                duration: 3000,
                isClosable: true,
            });
        } finally {
            setIsLoading(false);
        }
    };

    return (
        <Flex
            minH={'100vh'}
            width={'100vw'}
            align={'center'}
            justify={'center'}
            bg={'gray.50'}
        >
            <Stack spacing={8} mx={'auto'} width={'xl'} py={12} px={6}>
                <Box
                    rounded={'lg'}
                    bg={'white'}
                    boxShadow={'lg'}
                    p={10}
                >
                    <Stack spacing={8}>
                        <Stack align={'center'}>
                            <Heading fontSize={'3xl'}>Sign in to Todo System</Heading>
                        </Stack>
                        <Stack spacing={6}>
                            <FormControl id="username">
                                <FormLabel>Username</FormLabel>
                                <Input
                                    type="text"
                                    value={username}
                                    onChange={(e) => setUsername(e.target.value)}
                                    size="lg"
                                />
                            </FormControl>
                            <FormControl id="password">
                                <FormLabel>Password</FormLabel>
                                <InputGroup size="lg">
                                    <Input
                                        type={show ? 'text' : 'password'}
                                        value={password}
                                        onChange={(e) => setPassword(e.target.value)}
                                        pr="4.5rem"
                                    />
                                    <InputRightElement width="4.5rem">
                                        <Button h="1.75rem" size="sm" variant="ghost" onClick={() => setShow(!show)}>
                                            {show ? <ViewOffIcon w={5} h={5} /> : <ViewIcon w={5} h={5} />}
                                        </Button>
                                    </InputRightElement>
                                </InputGroup>
                            </FormControl>
                            <Stack spacing={10}>
                                <Button
                                    bg={'blue.400'}
                                    color={'white'}
                                    size="lg"
                                    _hover={{
                                        bg: 'blue.500',
                                    }}
                                    onClick={handleLogin}
                                    isLoading={isLoading}
                                >
                                    Sign in
                                </Button>
                            </Stack>
                        </Stack>
                    </Stack>
                </Box>
            </Stack>
        </Flex>
    );
};

export default Login;
